# 《食光小馆》

用 Unity 6（6000.0.30f1）制作的 2D 像素餐馆经营叙事 demo。场景、地图、美术和 UI 由代码在运行时生成，仓库里的 `SampleScene` 只是启动壳。

## 直接玩

| 平台 | 入口 | 说明 |
| --- | --- | --- |
| Windows 64 位 | [下载 v1.0 压缩包](https://github.com/LILAtzqa/shiguang-xiaoguan/releases/download/v1.0/shiguang-xiaoguan-windows.zip) | 解压后双击 `食光小馆.exe`，无需安装 Unity |
| 浏览器 | [在线试玩（GitHub Pages）](https://lilatzqa.github.io/shiguang-xiaoguan/) | 桌面 Chrome / Edge，首次加载需下载几十 MB 资源 |

- Windows 版请保持 `食光小馆.exe` 与 `食光小馆_Data` 在同一目录。
- 在线版第一次进入时先点一下游戏画面，浏览器才会把键盘和声音交给游戏。
- 在线版托管在 GitHub Pages，某些网络（尤其是中国大陆直连）可能加载很慢；如果长时间停在 Unity 图标，请改用 Windows 版，或开启网络加速后重试。

## 操作

| 操作 | 键 |
| --- | --- |
| 走路 | 方向键 / WASD |
| 互动：买菜、上菜、存食材、看配方 | E |
| 继续对白 / 下锅 / 跳过结尾演出 | 空格 |
| 选择 | 1-5（灶台选料为 1-9 / 0） |
| 重开 | R |

## 从源码运行

1. 安装 **Unity 6000.0.30f1**。
2. 下载整个仓库（不要只下载 `Assets`），用 Unity Hub 添加仓库根目录。根目录下需要同时有 `Assets`、`Packages`、`ProjectSettings`。
3. 首次导入完成后，打开 `Assets/Scenes/SampleScene.unity`，按 Play。

## 自己构建

构建目录跟着工程走，默认输出到 `Builds/`（不进入版本库）。

- **Windows 64 位**：菜单 `Tools > DSH > Build Windows Player` → `Builds/食光小馆`
- **WebGL**：先在 Unity Hub 给 6000.0.30f1 安装 **WebGL Build Support**，再执行 `Tools > DSH > Build WebGL` → `Builds/WebGL`

WebGL 构建已开启 Gzip 压缩 + Decompression Fallback（GitHub Pages 不能自定义响应头），并会在输出目录生成 `.nojekyll`，可直接作为 GitHub Pages 站点根目录发布。本地预览 WebGL 时请在 `Builds/WebGL` 启动一个静态 HTTP 服务器再访问，不能直接双击 `index.html`。

## 说明

- 中文字体使用 OFL 授权的 Fusion Pixel（`Assets/Resources/fonts/fusion10.ttf`）；当前源码和构建中已不再包含不可分发的 SimHei。
- 外部素材与协议见 [CREDITS.md](CREDITS.md)。
- 早期设计与玩法说明保存在 [README-食光小馆.md](README-食光小馆.md)，可能落后于当前版本。
