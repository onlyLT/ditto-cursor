# Ditto Cursor · 百变怪桌面伙伴

**[打开游乐场，直接试玩](https://onlylt.github.io/ditto-cursor/)**　·　[电脑鼠标版](https://onlylt.github.io/ditto-cursor/dist/)　·　[手机触屏版](https://onlylt.github.io/ditto-cursor/mini/)

一只跟着鼠标跑的百变怪。急转弯时，它的脑袋先转，身体和尾巴再追上来。双击试试，看看这次会变成谁。

[![点击试玩 · 百变怪的跟随、弹跳、分身、泡泡、拉伸、休息动作与十种形态](docs/preview.png)](https://onlylt.github.io/ditto-cursor/)

## 在线试玩

点上面的预览图会自动选择适合当前设备的版本。两版都在浏览器里运行，无需安装或登录。

| 直接打开 | 玩法 |
| --- | --- |
| [电脑鼠标版 · 像素游乐场](https://onlylt.github.io/ditto-cursor/dist/) | 移动鼠标让百变怪追着跑，双击变身，滚动滚轮翻跟头。打开「变身图鉴」可以逐帧看动作。 |
| [手机触屏版 · 贴纸游乐场](https://onlylt.github.io/ditto-cursor/mini/) | 用手指拖动，轻点弹跳、长按压扁、双击变身。也可以直接点选十种形态。 |

网页里的百变怪只在当前页面活动。想让它跟着鼠标穿过桌面和其他应用窗口，请选择下方对应系统的桌面版。

## 下载

| 版本 | 使用方式 |
| --- | --- |
| [Windows 桌面版 · DittoCursor.exe](https://github.com/onlyLT/ditto-cursor/raw/refs/heads/main/downloads/DittoCursor.exe) | 双击运行，免安装。百变怪在桌面和其他应用上方跟随，点击会穿透到下方窗口。 |
| [macOS 13+ · 通用版 ZIP](https://github.com/onlyLT/ditto-cursor/raw/refs/heads/main/downloads/DittoCursor-macOS.zip) | Apple Silicon 和 Intel 通用。解压后打开 Ditto Cursor.app，从菜单栏设置。预览版尚未经过 Apple 公证。[首次打开说明](companion/README.md#macos) |
| Linux · X11 · [x86_64](https://github.com/onlyLT/ditto-cursor/raw/refs/heads/main/downloads/DittoCursor-Linux-x86_64.tar.gz) / [ARM64](https://github.com/onlyLT/ditto-cursor/raw/refs/heads/main/downloads/DittoCursor-Linux-arm64.tar.gz) | 需要 GTK 3。完整解压后运行目录中的 `DittoCursor`。再次运行打开设置。[使用说明](companion/README.md) |
| [Linux · GNOME Wayland 扩展 ZIP](https://github.com/onlyLT/ditto-cursor/raw/refs/heads/main/downloads/DittoCursor-GNOME.zip) | 面向 GNOME Shell 45–51，使用贴纸画风，从顶栏切换形态。按[扩展安装说明](companion/gnome/README.md)启用。其他 Wayland 桌面暂未适配。 |
| [下载离线版 · ditto-playground.html](https://github.com/onlyLT/ditto-cursor/raw/refs/heads/main/downloads/ditto-playground.html) | 需要断网使用时，保存这个文件后用浏览器打开。也可以[直接在线玩](https://onlylt.github.io/ditto-cursor/dist/)。 |

**Windows、macOS 和 Linux X11** 均提供 **贴纸、立体、像素** 三种画风，支持十种形态、调整大小、透明度和跟随速度。macOS 和 Linux 为预览版，使用预绘制动作帧，保留系统指针。Linux 可运行 `echo "$XDG_SESSION_TYPE"` 区分 x11 与 wayland，用 `uname -m` 查看处理器架构。

**Windows 版**只需一个 EXE，无需管理员权限，无需联网。单击托盘图标或再次运行可打开设置。隐藏系统光标默认关闭，启用后可用 **Ctrl + Alt + F8** 恢复。详见 [Windows 设置与使用说明](desktop/README.md)。

## 试试这些动作

| 鼠标操作 | 百变怪的反应 |
| --- | --- |
| 移动、急停 | 转身追赶，停下后轻轻回弹 |
| 单击、双击 | 弹跳冒爱心、随机变身 |
| 右键、按下滚轮 | 分身合体、钻进泡泡 |
| 长按、拖拽 | 被压扁、拉成果冻 |
| 滚动、快速来回摇晃 | 翻跟头、眼冒金星 |
| 停下约 13 秒 | 打瞌睡，轻轻移动即可唤醒 |

在 Windows 版打开「场景道具」，去碰一碰草莓、星星、蘑菇和蝴蝶。加上原形，一共有十种形态。

## 从源码运行

macOS 与 Linux X11 使用 Go 和系统原生界面，详见[构建与验证步骤](companion/README.md#源码与验证)。GNOME Shell 使用[独立扩展](companion/gnome/)。

在仓库根目录打开 Windows PowerShell。使用 .NET Framework 4.x 自带的 C# 编译器和 WinForms，以下命令会执行检查，并在仓库根目录生成 `DittoCursor.exe`。

```powershell
.\desktop\build.ps1 -Test -Output .\DittoCursor.exe
```

网页版直接打开 `dist/index.html` 即可。使用 Node.js 22 运行 `node test/smoke.cjs` 检查交互，运行 `node offline.cjs` 在仓库上一级生成单文件「百变怪游乐场.html」。

手机触屏版源码在 `mini/`。打包小红书小工具时，将该目录的**内容**压缩为 ZIP，确保 `index.html` 位于压缩包根目录。图集在 `mini/assets/`，无需申请设备权限。

<details>
<summary>下载文件的 SHA-256 校验值</summary>

```text
e7d4fde2a2dec0de3d85a664085e01016bff8250628b95699d92ab7f79baebca  DittoCursor.exe
9ca2ce86aca9af1db9d6f51d4fa23a820a5e9be5f61112ca4a119356bba9a738  DittoCursor-macOS.zip
f41ff8528a17786ed3763553294ccb955fed23bced602e72eae91ec5949821e6  DittoCursor-Linux-x86_64.tar.gz
38cd6c303ca18bfa5cef83a96aef200fb9c090e6465d35df4afaa571c32e2ff3  DittoCursor-Linux-arm64.tar.gz
31f93197a96d6da4743d74d2187b005ce97fe823b108f39a79da3c592588e247  DittoCursor-GNOME.zip
ffa3c8dfe623b0843768af2db8bb7de1d789afc480887ac6f8a8bc700c1c9591  ditto-playground.html
```

</details>

## 致谢与声明

鼠标互动的灵感来自 [Cat Cursor](https://cat-cursor-xi.vercel.app/)。本项目为非官方同人作品，与宝可梦官方无关联。宝可梦角色、名称和商标等权利归各自权利人所有。

网页版使用 [Fusion Pixel Font](https://github.com/TakWolf/fusion-pixel-font) 字形子集，随附 [SIL Open Font License 1.1](dist/fonts/LICENSE.txt)。
