# CREDITS

## 字体

| 文件 | 作者 | 协议 | 用途 |
|---|---|---|---|
| `Assets/Resources/fonts/fusion10.ttf` | TakWolf | **OFL-1.1** | 游戏全部中文文字（10px 像素字体，23976 字） |

来源：<https://github.com/TakWolf/fusion-pixel-font>（经 npm 镜像 `@fontsource/fusion-pixel-10px-monospaced-sc` 取得 woff2，转为 TTF）

> `simhei.ttf` 仍留在 `Resources/fonts/` 作为兜底，**不可商用、不可分发**，发布前请删除。

## 美术

大部分像素图由 `Assets/Scripts/Core/SpriteFactory.cs` 在运行时用代码绘制，无外部素材。

### 外部素材

| 文件 | 作者 | 协议 | 来源 | 用途 |
|---|---|---|---|---|
| `Assets/Resources/art/chinese_icons.png` | pixel-archer | **CC0** | <https://opengameart.org/content/chinese-icons> | 图集 3×3，取右下角「卷轴」作为厨房墙上的配方板 |

其余部分（地板、墙、桌凳、灶台、人物、食材、灯笼、窗、福字、存钱罐）均为程序绘制。

### 换皮入口

`Assets/Resources/art/` 下放同名 PNG 即可覆盖对应贴图，清单见 `ART-贴图清单.md`。
导入设置由 `Assets/Editor/ArtImporter.cs` 自动处理（PPU 16、Point、不压缩）。

## 音频

| 文件 | 作者 | 协议 | 来源 | 用途 |
|---|---|---|---|---|
| `Assets/Resources/audio/bgm_day.ogg` | spring-spring | **CC0** | <https://opengameart.org/content/chipnese> | 主 BGM，55 秒，循环 |
| `Assets/Resources/audio/amb_rain.mp3` | ogrebane | **CC0** | <https://opengameart.org/content/rain-gutter-loop> | 巷子环境声，雨水管，62 秒，循环 |
| `Assets/Resources/audio/amb_crowd.wav` | randommind | **CC0** | <https://opengameart.org/content/medieval-kings-feast> | 餐馆人声，宴席环境，81 秒，循环（已转单声道 22kHz） |

**音效与收音机底噪目前是程序合成的**（`Assets/Scripts/Core/Audio.cs` 的 `Synth` / `SynthLoop`）：
脚步、切菜、落币、翻页、打字机，以及时代之声里的收音机沙沙声。

想换成真实音效：把 ogg/wav 放进 `Assets/Resources/audio/`，命名
`sfx_step` / `sfx_chop` / `sfx_coin` / `sfx_page` / `sfx_type` / `amb_radio`，
`Audio` 会自动优先用文件。

音频通道：BGM（循环音乐）/ Ambience（环境声）/ SFX（一次性），三条互相独立。

## 政策原文出处

| 原文                          | 出处                       |
| --------------------------- | ------------------------ |
| 确保谷物基本自给、口粮绝对安全             | 《中国的粮食安全》白皮书，2019 年 10 月 |
| 最严谨的标准、最严格的监管、最严厉的处罚、最严肃的问责 | 食品安全「四个最严」               |
| 树立大食物观                      | 2023 年中央一号文件             |
| 《积极发展老年助餐服务行动方案》            | 2023 年 10 月（仅引用文件名）      |

收音机段落（1993 年粮票停用）为情景再现，非原始录音。
