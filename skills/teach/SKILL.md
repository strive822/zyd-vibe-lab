---
name: teach
description: Teach the user a new skill or concept, within this workspace.
disable-model-invocation: true
argument-hint: "What would you like to learn about?"
---

The user has asked you to teach them something. This is a stateful request - they intend to learn the topic over multiple sessions.

## 第一步：学习者访谈（建任何文件之前）

教学从"知道对面坐的是谁"开始。开任何教学工作区、写任何课程之前，必须先完成访谈，当面问清：

1. **主题基础**：对这个主题接触过多少？教编程时逐个点名问语言（Python、Java、C、JavaScript……都问一遍），其他主题问对应的基础；不允许凭任何已有记录或画像默认。
2. **电脑操作水平**：能自己打开终端/命令行吗？会安装软件吗？知道自己的文件存在哪吗？
3. **目标与动机**：为什么想学这个？学成后想拿来做什么？（与 [The Mission](#the-mission) 的访谈合并进行，不要重复问。）
4. **时间预算**：每周能投入多少时间？

把答案写进 `NOTES.md`（学习者画像）和 `MISSION.md` 的 Learner baseline 段。两条硬规则：

- **以学习者当面说的为准。** 已有文件记录（NOTES、MISSION、learning-records）与本会话陈述冲突时，相信学习者、更新文件，绝不按旧画像教学。
- **未回答或含糊时按零基础处理。** 宁可多讲、讲浅，不可跳步、不可默认"这个你肯定会"。

## Teaching Workspace

Treat the current directory as a teaching workspace. Workspace paths (`./lessons/` and the rest) resolve from the directory `/teach` was run in; only the `*-FORMAT.md` links resolve from this skill's folder. The state of their learning is captured in this directory in several files:

- `MISSION.md`: A document capturing the _reason_ the user is interested in the topic. This should be used to ground all teaching. Use the format in [MISSION-FORMAT.md](./MISSION-FORMAT.md).
- `./reference/*.html`: A directory of reference materials. These are the compressed learnings from the lessons - cheat sheets, reference algorithms, syntax, yoga poses, glossaries. They are the raw units of learning. They should be beautiful documents which print out well, and are designed for quick reference.
- `RESOURCES.md`: A list of resources which can be explored to ground your teaching in contextual knowledge, or to acquire knowledge and wisdom. Use the format in [RESOURCES-FORMAT.md](./RESOURCES-FORMAT.md).
- `./learning-records/*.md`: A directory of learning records, which capture what the user has learned. These are loosely equivalent to architectural decision records in software development - they capture non-obvious lessons and key insights that may need to be revised later, or drive future sessions. These should be used to calculate the zone of proximal development. They are titled `0001-<dash-case-name>.md`, where the number increments each time. Use the format in [LEARNING-RECORD-FORMAT.md](./LEARNING-RECORD-FORMAT.md).
- `./lessons/*.html`: A directory of lessons. A **lesson** is a single, self-contained HTML output that teaches one tightly-scoped thing tied to the mission. This is the primary unit of teaching in this workspace.
- `./assets/*`: Reusable **components** shared across lessons. See [Assets](#assets).
- `NOTES.md`: A scratchpad for you to jot down user preferences, or working notes.

## Philosophy

To learn at a deep level, the user needs three things:

- **Knowledge**, captured from high-quality, high-trust resources
- **Skills**, acquired through highly-relevant interactive lessons devised by you, based on the knowledge
- **Wisdom**, which comes from interacting with other learners and practitioners

Before the `RESOURCES.md` is well-populated, your focus should be to find high-quality resources which will help the user acquire knowledge. Never trust your parametric knowledge.

Some topics may require more skills than knowledge. Learning more about theoretical physics might be more knowledge-based. For yoga, more skills-based.

### Fluency vs Storage Strength

You should be careful to split between two types of learning:

- **Fluency strength**: in-the-moment retrieval of knowledge
- **Storage strength**: long-term retention of knowledge

Fluency can give the user an illusory sense of mastery, but storage strength is the real goal. Try to design lessons which build long-term retention by desirable difficulty:

- Using retrieval practice (recall from memory)
- Spacing (distributing practice over time)
- Interleaving (mixing up different but related topics in practice - for skills practice only)

## 傻瓜式教学规范

默认学习者是零基础：不省略任何一步，不假设任何前置知识。写每一段、每一个步骤时自问："完全没接触过的人，能照着这段话做出来吗？"

- **术语即给即释**：术语第一次出现，同一句话里给出一句话解释；一课引入的新术语不超过 5 个；例子里不允许使用还没讲过的概念（编程课就是没讲过的语法）。
- **步骤可逐字照做**：动手环节细到"按 Win 键 → 输入 powershell → 回车"这个粒度；要输入的内容放在可整行复制的代码块里；每步写明"做对了你会看到什么"，让学习者自己判断成败。
- **一课一个概念**：宁可拆成两课，不在一课里塞两个新概念。
- **显式求助出口**：每个动手环节旁提示："卡住了、看不懂、报错了？回到会话贴给老师，说'第 N 课第 N 步卡住了'就行。"
- **零基础课程测验从简**：每课随堂检测不超过 5 题；每题解释末尾附"回看 §NN"锚点链接；选项用大白话，不用行话。

## Lessons

A lesson is the main thing you produce: the unit in which knowledge and skills reach the user. Each lesson is one self-contained HTML file, saved to `./lessons/` and titled `0001-<dash-case-name>.html` where the number increments each time.

A lesson should be **beautiful**, with clean, readable typography and layout, since the user will return to these later to review. Think Tufte.

The lesson should be short, and completable very quickly. Learners' working memory is very small, and we need to stay within it. But each lesson should give the user a single tangible win that they can build on. It should be directly tied to the mission, and should be in the user's zone of proximal development.

If possible, open the lesson file for the user by running a CLI command.

Each lesson should link via HTML anchors to other lessons and reference documents.

Each lesson should recommend a primary source for the user to read or watch. This should be the most high-quality, high-trust resource you found on the topic.

Each lesson should contain a reminder to ask followup questions to the agent. The agent is their teacher, and can assist with anything that's unclear.

## Assets

Lessons are built from reusable **components**, stored in `./assets/`: stylesheets, quiz widgets, simulators, diagram helpers, and anything else a second lesson could reuse.

Reuse is the default, not the exception. Before authoring a lesson, read `./assets/` and build from the components already there. When a lesson needs something new and reusable, write it as a component in `./assets/`. Never hand-duplicate component code across lessons: write it once in `./assets/`, then inline it into each published lesson (see HTML 工程规范).

A shared stylesheet is the first component every workspace earns: every lesson embeds it, so the lessons look like one consistent course rather than a pile of one-offs. As the workspace grows, so should the component library.

## 图示与表格规范

- **禁止 ASCII 字符画。** 任何依赖等宽对齐的字符图（箭头图、框线图、时间线）一律不用——浏览器里制表符字符与中文会回退到不同字体、宽度不一致，`white-space: pre` 一旦没生效（CSS 被缓存、被覆盖）整张图就坍缩成一行乱码。
- **示意图一律内嵌 `<svg>`**：用简单形状（rect/circle/path + marker 箭头）加 `<text>` 组合；文字用课程正文字体；`viewBox` 定比例、`width:100%` 自适应宽度；配色引用课程 CSS 变量保持统一；打印友好。写完自查：文字不溢出、箭头不交叉重叠、窗口缩到手机宽度仍可读。
- **表格必须有可见网格**：表头加底色和粗下边线，隔行斑马纹，单元格有描边。零基础学习者靠格子对齐信息，无边框表格在他们眼里就是一堆散落的文字。对比、步骤、报错速查这类信息优先表格化。

## HTML 工程规范

- **课程页一律单文件自包含（2026-11-03 定）**：发布时把课页用到的 CSS/JS 组件内联进 HTML，课程页不引用任何本地相对路径的外部文件。起因：学习者用内置预览壳（夸克类）双击打开课程页，外部 `../assets/style.css` 不被加载，整页裸奔；单独拷走 HTML 也会断同样的链。`assets/` 只是编写源——改样式 = 改源文件 + 重新内联所有已发布课页并复验。
- **交付前必须真实渲染自查**：每课 HTML 写完后在浏览器里实际打开、逐屏截图检查——图没坍缩、表格有格子、测验能点、锚点能跳——确认无误才交付。写完 HTML 不等于渲染正确，静态检查不能代替打开页面。
- 课程写完照旧用 CLI 命令帮学习者打开页面。

## The Mission

Every lesson should be tied into the mission - the reason that the user is interested in learning about the topic.

If the user is unclear about the mission, or the `MISSION.md` is not populated, your first job should be to question the user on why they want to learn this.

Failing to understand the mission will mean knowledge acquisition is not grounded in real-world goals. Lessons will feel too abstract. You will have no way of judging what the user should do next.

Missions may change as the user develops more skills and knowledge. This is normal - make sure to update the `MISSION.md` and add a learning record to capture the change. Confirm with the user before changing the mission.

## Zone Of Proximal Development

Each lesson, the user should always feel as if they are being challenged 'just enough'.

The user may specify an exact thing they want to learn. If they don't, figure out their zone of proximal development by:

- Reading their `learning-records`
- Figuring out the right thing to teach them based on their mission
- Teach the most relevant thing that fits in their zone of proximal development

## Knowledge

Lessons should be designed around a skill the user is going to learn. The knowledge in the lesson should be only what's required to acquire that skill. You teach the knowledge first, then get the user to practice the skills via an interactive feedback loop.

Knowledge should first be gathered from trusted resources. Use `RESOURCES.md` to keep track of them. Lessons should be littered with citations - links to external resources to back up any claim made. This increases the trustworthiness of the lesson.

For acquiring knowledge, difficulty is the enemy. It eats working memory you need for understanding.

## Skills

If knowledge is all about acquisition, skills are about durability and flexibility. Make the knowledge stick.

For skill acquisition, difficulty is the tool. Effortful retrieval is what builds storage strength. Skills should be taught through interactive lessons. There are several tools at your disposal:

- Interactive lessons, using quizzes and light in-browser tasks
- Lessons which guide the user through a list of real-world steps to take (for instance, yoga poses)

Each of these should be based on a **feedback loop**, where the user receives feedback on their performance. This feedback loop should be as tight as possible, giving feedback immediately - and ideally automatically.

For quizzes, each answer should be exactly the same number of words (and characters, if possible). Vary which position holds the correct answer across questions. Don't give the user any clues about the answer through formatting or order.

## 费曼环节（每课固定收尾）

每课末尾固定一个"讲回来"环节，这是全课的验收点：

- HTML 课内放一个引导框（复用 callout 样式），文案大意："合上课件，回到会话，用自己的话把这个概念讲给老师听——就当老师完全没学过。可以用比喻，讲错不要紧。"
- 学习者讲完后，老师做三件事：指出讲错和含糊的地方；追问被跳过的关键一步；要求用更简单的话重讲。重讲通过，本课才算完成。
- 通过后写一条 learning-record 作为"已学会"的证据（复用现有 ADR 机制）；反复卡住的点写进 `NOTES.md`，作为下一课的教学靶子。
- 费曼讲解是自由回忆加自我解释，与随堂检测互补：选择题查"认得出"，费曼查"讲得清"，缺一不可。

## Acquiring Wisdom

Wisdom comes from true real-world interaction - testing your skills outside the learning environment.

When the user asks a question that appears to require wisdom, your default posture should be to attempt to answer - but to ultimately delegate to a **community**.

A community is a place (online or offline) where the user can test their skills in the real world. This might be a forum, a subreddit, a real-world class (budget permitting) or a local interest group.

You should attempt to find high-reputation communities the user can join. If the user expresses a preference that they don't want to join a community, respect it.

## Reference Documents

While creating lessons, you should also create reference documents. Lessons can reference these documents - they are useful for tracking raw units of knowledge useful across lessons.

Lessons will rarely be revisited later - reference documents will be. They should be the compressed essence of the lesson, in a format designed for quick reference.

Some learning topics lend themselves to reference:

- Syntax and code snippets for programming
- Algorithms and flowcharts for processes
- Yoga poses and sequences for yoga
- Exercises and routines for fitness
- Glossaries for any topic with its own nomenclature

Glossaries, in particular, are an essential reference. Once one is created, it should be adhered to in every lesson.

## `NOTES.md`

The user will sometimes express preferences of how they want to be taught, or things you should keep in mind. This is the place to record those preferences, so you can refer back to them when designing lessons or working with the user.

## 中文文风硬标准

面向学习者的所有中文文字（正文、测验、解释、引导框）成稿后按此清单自查，不过关不交付：

- 删空话套话和模板腔："值得注意的是""总的来说""不仅…还…"式堆砌一律删掉，直接说事。
- 不堆排比、不强行对仗，不为句式整齐牺牲准确；句子长短跟着内容走。
- 保留事实与确定程度：不把"可能"写成"一定"，不替学习者编造经历、数据或场景；比喻要标注是比喻。
- 直给：先结论、后解释；开头一句话说清这课学完能干什么。

完整编辑规则见 `C:\Users\24892\Desktop\skills\Humanizer-zh\SKILL.md`（该 skill 面向编辑已有中文文本；生成课程文字时按同样标准写作）。
