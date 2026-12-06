//! WorkBuddy 积分：计费请求头经本机 DPAPI 保存，只发给计费服务。
//!
//! 官网字段可能变化，因此解析按常见命名容错；拿不到积分就报错，不把失败画成 0。
use super::{workbuddy::Credits, Account, Amount, Snapshot, Window};
use std::{io::{Read, ErrorKind}, path::PathBuf, sync::mpsc};
use serde_json::Value;

pub(crate) const ENDPOINT: &str =
    "https://www.workbuddy.cn/billing/meter/get-user-resource-summary";

/// 只接受 Cookie / Authorization 两种头，其余行忽略，避免把无关 Cookie 发出去。
pub(crate) fn normalize(raw: &str) -> Result<String, String> {
    let mut kept = Vec::new();
    let mut has_auth = false;
    for line in raw.lines() {
        let line = line.trim();
        if line.is_empty() {
            continue;
        }
        let Some((name, value)) = line.split_once(':') else {
            return Err("请粘贴「名称: 值」形式的请求头".into());
        };
        if value.trim().is_empty() {
            return Err(format!("请求头 {} 没有值", name.trim()));
        }
        // 认证头至少要有 Cookie 或 Authorization；只有 x-client-platform 不算连接（F17）。
        match name.trim().to_ascii_lowercase().as_str() {
            "cookie" | "authorization" => {
                has_auth = true;
                kept.push(format!("{}: {}", name.trim(), value.trim()))
            }
            "x-client-platform" => kept.push(format!("{}: {}", name.trim(), value.trim())),
            _ => {}
        }
    }
    if !has_auth {
        return Err("请粘贴包含 Cookie 或 Authorization 的计费请求头".into());
    }
    Ok(kept.join("\n"))
}

pub(crate) fn header_pairs(raw: &str) -> Vec<(String, String)> {
    raw.lines()
        .filter_map(|line| line.split_once(':'))
        .map(|(name, value)| (name.trim().to_string(), value.trim().to_string()))
        .collect()
}

fn blob_path(id: &str) -> Result<PathBuf, String> {
    if !id.strip_prefix("WorkBuddy-").is_some_and(|suffix| !suffix.is_empty() && suffix.bytes().all(|b| b.is_ascii_digit())) {
        return Err("旧 WorkBuddy 账号标识无效".into());
    }
    Ok(crate::model::config_dir().join(format!("workbuddy-{id}.bin")))
}

pub(crate) fn store_header(id: &str, raw: &str) -> Result<(), String> {
    let header = normalize(raw)?;
    let blob = protect(header.as_bytes())?;
    crate::model::atomic_write(&blob_path(id)?, &blob).map_err(|_| "无法保存计费请求头".to_string())
}

pub(crate) fn load_header(id: &str) -> Result<String, String> {
    let raw = std::fs::read(blob_path(id)?).map_err(|_| "没有保存计费请求头".to_string())?;
    let plain = unprotect(&raw)?;
    String::from_utf8(plain).map_err(|_| "保存的请求头已损坏".to_string())
}

pub(crate) fn forget_header(id: &str) -> Result<(), String> {
    match std::fs::remove_file(blob_path(id)?) {
        Ok(()) => Ok(()),
        Err(error) if error.kind() == ErrorKind::NotFound => Ok(()),
        Err(_) => Err("无法移除已保存的 WorkBuddy 请求头，请重试".into()),
    }
}

fn old_blob(path: &std::path::Path) -> Result<Option<Vec<u8>>, String> {
    match std::fs::read(path) {
        Ok(bytes) => Ok(Some(bytes)),
        Err(error) if error.kind() == ErrorKind::NotFound => Ok(None),
        Err(_) => Err("无法安全备份原 WorkBuddy 请求头，请重试".into()),
    }
}

pub(crate) struct CheckedHeader {
    header: String,
    pub(crate) snapshot: Snapshot,
}

pub(crate) struct Connect {
    result: mpsc::Receiver<Result<CheckedHeader, String>>,
}
impl Connect {
    pub(crate) fn start(raw: String) -> Self {
        let (sender, result) = mpsc::channel();
        std::thread::spawn(move || {
            let verified = check_header(&super::http_agent(), &raw);
            let _ = sender.send(verified);
        });
        Self { result }
    }

    pub(crate) fn poll(&self) -> Option<Result<CheckedHeader, String>> {
        match self.result.try_recv() {
            Ok(value) => Some(value),
            Err(mpsc::TryRecvError::Empty) => None,
            Err(mpsc::TryRecvError::Disconnected) => Some(Err("WorkBuddy 验证提前结束，请重试".into())),
        }
    }
}

fn check_header(agent: &ureq::Agent, raw: &str) -> Result<CheckedHeader, String> {
    let header = normalize(raw)?;
    let snapshot = request(agent, &header).map_err(|(message, _)| message)?;
    Ok(CheckedHeader { header, snapshot })
}

impl CheckedHeader {
    pub(crate) fn commit(&self, id: &str, save_config: impl FnOnce() -> Result<(), String>) -> Result<(), String> {
        commit_header(id, &self.header, save_config)
    }
}

fn commit_header(id: &str, header: &str, save_config: impl FnOnce() -> Result<(), String>) -> Result<(), String> {
    let path = blob_path(id)?;
    let original = old_blob(&path)?;
    store_header(id, header)?;
    if let Err(error) = save_config() {
        match original {
            Some(bytes) => crate::model::atomic_write(&path, &bytes)
                .map_err(|_| "保存账号失败，且无法恢复原 WorkBuddy 请求头".to_owned())?,
            None => forget_header(id)?,
        }
        return Err(error);
    }
    Ok(())
}

fn find_number(value: &Value, keys: &[&str]) -> Option<f64> {
    keys.iter().find_map(|key| {
        let raw = value.get(*key)?;
        raw.as_f64()
            .or_else(|| raw.as_str()?.trim().parse().ok())
            .filter(|number| number.is_finite())
    })
}

fn find_text(value: &Value, keys: &[&str]) -> Option<String> {
    keys.iter().find_map(|key| {
        let raw = value.get(*key)?;
        raw.as_str()
            .map(str::trim)
            .filter(|text| !text.is_empty())
            .map(str::to_owned)
    })
}

fn credit_window(label: String, remaining: f64, total: f64) -> Window {
    Window {
        label,
        seconds: None,
        remaining: (remaining / total * 100.0).clamp(0.0, 100.0) as f32,
        reset: None,
        amount: Some(Amount::new(remaining, total)),
    }
}

/// 成功、零积分与失败必须分开：没有积分字段算失败，积分恰好为 0 是有效快照。
///
/// 官网真实返回：`data.TotalCredits` + `data.CreditGroups[]` + `data.SubscriptionPackageName`。
pub(crate) fn parse(value: &Value) -> Result<Snapshot, String> {
    if let Some(code) = value.get("code").or_else(|| value.get("errcode")).and_then(Value::as_i64) {
        if code != 0 {
            return Err(format!("计费服务返回错误（{code}）"));
        }
    }
    if value.get("success").and_then(Value::as_bool) == Some(false) {
        return Err("计费请求未通过，请重新粘贴请求头".into());
    }
    let data = value.get("data").filter(|data| data.is_object()).unwrap_or(value);
    let points = find_number(data, &["TotalCredits", "totalCredits", "points", "remaining_points", "remain_points", "available_points", "left_points", "total_points", "balance", "credit", "score"])
        .ok_or_else(|| "计费服务没有返回积分".to_string())?;
    if points < 0.0 {
        return Err("计费服务返回了无效的积分".into());
    }
    let plan = find_text(data, &["SubscriptionPackageName", "subscriptionPackageName", "plan_name", "package_name", "plan", "package", "product_name", "tier", "resource_name"]).unwrap_or_default();
    let mut snapshot = Snapshot {
        plan: if plan.is_empty() { "WorkBuddy".into() } else { plan },
        at: chrono::Utc::now().timestamp(),
        ..Default::default()
    };
    let mut packages = Vec::new();
    if let Some(groups) = data.get("CreditGroups").and_then(Value::as_array) {
        for group in groups {
            let Some(remain) = find_number(group, &["CycleRemainCapacity", "remaining"]) else { continue };
            let Some(total) = find_number(group, &["CycleTotalCapacity", "total"]) else { continue };
            if total <= 0.0 || remain < 0.0 { continue; }
            let name = find_text(group, &["Name", "name"]).unwrap_or_else(|| "积分".into());
            packages.push((name.clone(), remain));
            snapshot.extra.push(credit_window(name, remain, total));
        }
    }
    if packages.is_empty() {
        if let Some(total) = find_number(data, &["Total", "total", "quota", "limit", "monthly_points"]).filter(|total| *total > 0.0) {
            snapshot.extra.push(credit_window(snapshot.plan.clone(), points, total));
        }
    }
    snapshot.credits = Some(Credits { remaining: points, packages });
    Ok(snapshot)
}

#[cfg(windows)]
fn protect(plain: &[u8]) -> Result<Vec<u8>, String> {
    use windows::Win32::Security::Cryptography::{
        CryptProtectData, CRYPTPROTECT_UI_FORBIDDEN, CRYPT_INTEGER_BLOB,
    };
    let input = CRYPT_INTEGER_BLOB {
        cbData: plain.len() as u32,
        pbData: plain.as_ptr() as *mut u8,
    };
    let mut output = CRYPT_INTEGER_BLOB::default();
    unsafe {
        CryptProtectData(
            &input,
            None,
            None,
            None,
            None,
            CRYPTPROTECT_UI_FORBIDDEN,
            &mut output,
        )
    }
    .map_err(|_| "无法加密请求头（DPAPI）".to_string())?;
    let bytes =
        unsafe { std::slice::from_raw_parts(output.pbData, output.cbData as usize) }.to_vec();
    unsafe {
        windows::Win32::Foundation::LocalFree(windows::Win32::Foundation::HLOCAL(
            output.pbData as *mut _,
        ));
    }
    let mut blob = b"DPAPI".to_vec();
    blob.extend_from_slice(&bytes);
    Ok(blob)
}

#[cfg(not(windows))]
fn protect(_: &[u8]) -> Result<Vec<u8>, String> {
    Err("仅支持 Windows 的本地加密".into())
}

#[cfg(windows)]
fn unprotect(blob: &[u8]) -> Result<Vec<u8>, String> {
    use windows::Win32::Security::Cryptography::{
        CryptUnprotectData, CRYPTPROTECT_UI_FORBIDDEN, CRYPT_INTEGER_BLOB,
    };
    let data = blob
        .strip_prefix(b"DPAPI")
        .ok_or_else(|| "请求头不是本机加密格式".to_string())?;
    let input = CRYPT_INTEGER_BLOB {
        cbData: data.len() as u32,
        pbData: data.as_ptr() as *mut u8,
    };
    let mut output = CRYPT_INTEGER_BLOB::default();
    unsafe {
        CryptUnprotectData(
            &input,
            None,
            None,
            None,
            None,
            CRYPTPROTECT_UI_FORBIDDEN,
            &mut output,
        )
    }
    .map_err(|_| "请求头无法解密，请重新粘贴".to_string())?;
    let bytes =
        unsafe { std::slice::from_raw_parts(output.pbData, output.cbData as usize) }.to_vec();
    unsafe {
        windows::Win32::Foundation::LocalFree(windows::Win32::Foundation::HLOCAL(
            output.pbData as *mut _,
        ));
    }
    Ok(bytes)
}

#[cfg(not(windows))]
fn unprotect(_: &[u8]) -> Result<Vec<u8>, String> {
    Err("仅支持 Windows 的本地加密".into())
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn headers_keep_only_cookie_and_authorization() {
        let raw = "Accept: */*\r\nCookie: sid=abc; uid=42\r\nAuthorization: Bearer tok\r\nSec-Fetch-Site: same-origin";
        let kept = normalize(raw).unwrap();
        assert_eq!(kept, "Cookie: sid=abc; uid=42\nAuthorization: Bearer tok");
        let pairs = header_pairs(&kept);
        assert_eq!(pairs.len(), 2);
        assert_eq!(pairs[0].0, "Cookie");
    }

    #[test]
    fn unrelated_or_malformed_headers_are_rejected() {
        assert!(
            normalize("Accept: */*").is_err(),
            "没有 Cookie/Authorization 不能保存"
        );
        assert!(normalize("Cookie sid=abc").is_err(), "缺少冒号要报格式错误");
        assert!(normalize("Cookie:").is_err(), "空值要报错");
    }

    #[test]
    fn points_parse_and_zero_is_not_an_error() {
        let snapshot = parse(
            &serde_json::json!({"code":0,"data":{"points":1280,"total":2000,"package_name":"Pro"}}),
        )
        .unwrap();
        assert!(snapshot.windows.is_empty());
        assert_eq!(snapshot.credits.as_ref().unwrap().remaining, 1280.0);
        assert!(snapshot.credits.as_ref().unwrap().remaining > 0.0);
        assert_eq!(snapshot.plan, "Pro");
        assert_eq!(snapshot.extra[0].amount.as_ref().unwrap().limit, 2000.0);

        let zero = parse(&serde_json::json!({"data":{"points":0,"plan":"Free"}})).unwrap();
        assert_eq!(zero.credits.as_ref().unwrap().remaining, 0.0);
        assert_eq!(
            zero.credits.as_ref().unwrap().remaining, 0.0,
            "零积分画空环，但仍是一条有效数据"
        );
        assert_eq!(zero.plan, "Free");
    }


    #[test]
    fn real_summary_payload_shows_total_and_groups() {
        let snapshot = parse(&serde_json::json!({
            "code": 0, "msg": "OK",
            "data": {
                "TotalCredits": "2407.60000128",
                "SubscriptionPackageName": "体验版",
                "IsPaidUser": false,
                "CreditGroups": [
                    {"Kind": "plan_base", "Name": "套餐基础积分", "CycleTotalCapacity": "500", "CycleRemainCapacity": "500", "CycleUsedCapacity": "0"},
                    {"Kind": "plan_bonus", "Name": "套餐赠送积分", "CycleTotalCapacity": "0", "CycleRemainCapacity": "0", "CycleUsedCapacity": "0"},
                    {"Kind": "benefit", "Name": "平台奖励积分", "CycleTotalCapacity": "3900", "CycleRemainCapacity": "1907.60000128", "CycleUsedCapacity": "1992.39999872"}
                ]
            }
        })).unwrap();
        assert_eq!(snapshot.plan, "体验版");
        assert!((snapshot.credits.as_ref().unwrap().remaining - 2407.6).abs() < 0.01);
        assert!(snapshot.credits.as_ref().unwrap().remaining > 0.0);
        assert_eq!(snapshot.extra.len(), 2, "零额度的分组不占一行");
        assert!(snapshot.extra[0].label.contains("套餐基础积分"));
        assert_eq!(snapshot.extra[0].amount.as_ref().unwrap().remaining, 500.0);
        assert!(snapshot.extra[1].label.contains("平台奖励积分"));
        assert!((snapshot.extra[1].amount.as_ref().unwrap().remaining - 1907.6).abs() < 0.01);
        assert!((snapshot.extra[1].remaining - 48.91).abs() < 0.1, "剩余占比 1907.6/3900");
    }

    #[test]
    fn zero_total_credits_is_still_valid() {
        let snapshot = parse(&serde_json::json!({"code":0,"data":{"TotalCredits":"0","SubscriptionPackageName":"体验版","CreditGroups":[]}})).unwrap();
        assert_eq!(snapshot.credits.as_ref().unwrap().remaining, 0.0);
        assert_eq!(snapshot.credits.as_ref().unwrap().remaining, 0.0);
    }

    #[test]
    fn failure_shapes_are_errors_not_zero_points() {
        assert!(parse(&serde_json::json!({"code":401,"msg":"session expired"})).is_err());
        assert!(parse(&serde_json::json!({"success":false})).is_err());
        assert!(
            parse(&serde_json::json!({"data":{}})).is_err(),
            "没有积分字段必须报错"
        );
        assert!(parse(&serde_json::json!({"data":{"points":-5}})).is_err());
    }

    #[test]
    fn text_numbers_and_string_points_are_accepted() {
        let snapshot = parse(&serde_json::json!({"data":{"points":"12.5","plan":"Lite"}})).unwrap();
        assert_eq!(snapshot.credits.as_ref().unwrap().remaining, 12.5);
        assert_eq!(snapshot.plan, "Lite");
    }

    #[test]
    fn verification_does_not_forward_extra_saved_headers() {
        let agent = ureq::AgentBuilder::new().redirects(0).middleware(|request: ureq::Request, _: ureq::MiddlewareNext| {
            assert_eq!(request.header("Cookie"), Some("test=synthetic"));
            assert!(request.header("X-Custom-Fixture").is_none());
            ureq::Response::new(200, "OK", r#"{"data":{"TotalCredits":1}}"#)
        }).build();
        let checked = check_header(&agent, "Cookie: test=synthetic\nX-Custom-Fixture: ignored").unwrap();
        assert_eq!(checked.snapshot.credits.unwrap().remaining, 1.0);
    }

    #[test]
    fn redirect_with_credit_payload_cannot_validate_a_header() {
        let agent = ureq::AgentBuilder::new().redirects(0).middleware(|_: ureq::Request, _: ureq::MiddlewareNext| {
            ureq::Response::new(302, "Found", r#"{"data":{"TotalCredits":10}}"#)
        }).build();
        assert!(check_header(&agent, "Cookie: test=synthetic").is_err());
    }

    #[cfg(windows)]
    #[test]
    fn failed_verification_and_config_write_keep_existing_encrypted_header() {
        let id = format!("WorkBuddy-{}01", std::process::id());
        let path = blob_path(&id).unwrap();
        store_header(&id, "Cookie: test=old").unwrap();
        let previous = std::fs::read(&path).unwrap();
        let agent = ureq::AgentBuilder::new().redirects(0)
            .middleware(|_: ureq::Request, _: ureq::MiddlewareNext| {
                Err(ureq::Error::Status(401, ureq::Response::new(401, "Unauthorized", "{}").unwrap()))
            }).build();
        assert!(check_header(&agent, "Cookie: test=expired").is_err());
        assert_eq!(std::fs::read(&path).unwrap(), previous);
        assert!(commit_header(&id, "Cookie: test=next", || Err("configuration failed".into())).is_err());
        assert_eq!(std::fs::read(&path).unwrap(), previous);
        assert_eq!(load_header(&id).unwrap(), "Cookie: test=old");
        forget_header(&id).unwrap();
    }

    #[cfg(windows)]
    #[test]
    fn header_is_encrypted_at_rest_and_round_trips() {
        let id = format!("WorkBuddy-{}", std::process::id());
        store_header(&id, "Cookie: sid=secret-value").unwrap();
        let path = blob_path(&id).unwrap();
        let raw = std::fs::read(&path).unwrap();
        assert!(raw.starts_with(b"DPAPI"));
        assert!(
            !raw.windows(6).any(|window| window == b"secret"),
            "落盘内容不能出现明文"
        );
        assert_eq!(load_header(&id).unwrap(), "Cookie: sid=secret-value");
        forget_header(&id).unwrap();
        assert!(!path.exists());
        assert!(load_header(&id).is_err());
    }
}

pub(super) fn fetch(account: &Account) -> Result<Snapshot, (String, u64)> {
    let raw = load_header(&account.id).map_err(|error| (error, 0))?;
    request(&super::http_agent(), &raw)
}

fn request(agent: &ureq::Agent, raw: &str) -> Result<Snapshot, (String, u64)> {
    let normalized = normalize(raw).map_err(|error| (error, 0))?;
    let pairs = header_pairs(&normalized);
    // 官网的用量接口是 POST + x-client-platform（缺这个头会 401）。
    let mut request=agent.post(ENDPOINT)
        .set("Accept","application/json, text/plain, */*")
        .set("Content-Type","application/json")
        .set("Origin","https://www.workbuddy.cn")
        .set("Referer","https://www.workbuddy.cn/profile/plans-usage")
        .set("User-Agent","Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/156.0.0.0 Safari/537.36 Edg/156.0.0.0");
    let mut platform=String::new();
    for (name,value) in &pairs {
        if name.eq_ignore_ascii_case("x-client-platform") { platform=value.clone(); }
        request=request.set(name,value);
    }
    if platform.is_empty() { request=request.set("x-client-platform","web"); }
    let response=request.send_string("{}").map_err(|e|match e{
        ureq::Error::Status(401|403,_)=>("计费请求头已过期，请重新粘贴".to_string(),0),
        ureq::Error::Status(429,r)=>("请求过于频繁，稍后自动重试".into(),r.header("Retry-After").and_then(|s|s.parse().ok()).unwrap_or(180).clamp(30,3600)),
        ureq::Error::Status(n,_)=>(format!("积分服务暂不可用（{n}）"),60),
        _=>("无法连接积分服务，请检查网络或代理".into(),30),
    })?;
    if !(200..300).contains(&response.status()) {
        return Err(("计费服务返回了无效的响应状态".into(), 60));
    }
    let mut body=String::new();response.into_reader().take(1024*1024).read_to_string(&mut body).map_err(|_|("读取积分响应失败".into(),30))?;
    let value=serde_json::from_str(&body).map_err(|_|("服务没有返回有效的积分数据".into(),60))?;
    parse(&value).map_err(|e|(e,60))
}
