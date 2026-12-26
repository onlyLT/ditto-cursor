# Ditto Cursor · macOS 与 Linux 桌面版（预览）

[下载各平台版本](https://github.com/onlyLT/ditto-cursor#下载) · [浏览器试玩](https://onlylt.github.io/ditto-cursor/)

## macOS

解压 `DittoCursor-macOS.zip`，将 `Ditto Cursor.app` 拖入「应用程序」，双击打开。支持 macOS 13 或更新版本的 Apple Silicon 和 Intel Mac。应用在菜单栏运行，点右上角的百变怪即可切换画风、选择形态、暂停或退出。没有 Dock 图标。

本预览包没有 Apple Developer ID 签名或公证，系统可能阻止打开。请先核对来源和校验值，参阅 [Apple 的安全说明](https://support.apple.com/zh-cn/102445)。也可以在 Mac 上按下方说明从源码构建，无需关闭系统安全功能。

## Linux · X11

在终端运行 `echo "$XDG_SESSION_TYPE"` 查看会话类型，用 `uname -m` 查看处理器。x86_64 选择 x86_64 包，aarch64 选择 arm64 包。需要 glibc、GTK 3.22 或更新的 GTK 3 和 libXi。可选音效使用系统已有的 `paplay` 或 `pw-play`。

完整解压下载包，保留可执行文件旁的 `assets` 目录。双击 `DittoCursor`，或从下载目录执行以下命令（ARM 设备把文件名里的 x86_64 改成 arm64）。

```sh
tar -xzf DittoCursor-Linux-x86_64.tar.gz
cd DittoCursor
./DittoCursor
```

启动时会打开设置。收起窗口后继续跟随，重新运行可再次打开设置。通过设置面板退出，或在该目录另开终端执行 `./DittoCursor --quit`。

## Linux · Wayland

GNOME Shell 45–51 使用单独的 [GNOME 扩展](https://github.com/onlyLT/ditto-cursor/tree/main/companion/gnome)。它使用贴纸画风，不需要运行 X11 程序。其他 Wayland 桌面尚未适配，可以用 X11 会话或浏览器试玩。

## 使用

- 跟随、转向、急停、单击跳跃、双击随机变身、右键分身、中键泡泡、长按压扁、拖拽、滚轮翻滚、晃动和静止约 13 秒后打盹。普通窗口下鼠标点击可穿透。部分桌面可能限制全局按键、滚轮或独占全屏下的悬浮显示。
- 本地应用提供贴纸、立体、像素三种画风，十种形态、四档大小和三档跟随速度及不透明度。立体和贴纸取自原渲染器的预绘制视角与动作帧。默认 36 像素，音效关闭，保留系统指针。暂不包含 Windows 专属的系统光标隐藏和场景道具。
- 只用鼠标位置、按键和滚动状态驱动动作，不记录轨迹，不采集键盘输入，不需要联网。选项保存在 macOS 的 `~/Library/Application Support/DittoCursor/`，或 Linux 的 `$XDG_CONFIG_HOME/DittoCursor/`（默认 `~/.config/DittoCursor/`）。退出后删除应用、资源和对应选项目录即可卸载。
- 命令行参数支持 `--settings`、`--pause`（切换暂停）、`--quit` 和 `--self-test`。macOS 上可执行文件位于应用包内的 `Contents/MacOS/DittoCursor`。

## 源码与验证

在仓库的 `companion/` 目录使用 Go 1.25+ 和 Python 3.10+。首次下载 Go 模块需要联网。运行程序无需安装 Go 或 Python。

```sh
python3 build.py --assets
go test ./...
CGO_ENABLED=0 go run . --self-test
CGO_ENABLED=0 go run .
```

运行 `python3 build.py` 交叉构建全部安装包，输出至 `build/downloads/`。可选 `--target macos`、`--target linux-amd64`、`--target linux-arm64` 或 `--target gnome`。macOS 本机打包时使用系统 codesign 做本地临时签名。在 Node.js 22+ 运行 `node --test gnome/test.mjs` 检查 GNOME 手势逻辑。

`mini/assets` 与 `desktop/assets` 分别提供贴纸、像素图集与音效，`volume/` 为相同动作的立体图集。Windows 可运行 `./volume/export/export.ps1 -Verify` 验证立体图集的导出。第三方依赖的许可证在 `licenses/`。

非官方同人作品，灵感来自 [Cat Cursor](https://cat-cursor-xi.vercel.app/)。
