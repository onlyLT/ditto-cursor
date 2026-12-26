# Ditto Cursor · GNOME Shell 扩展

在 GNOME 的 Wayland 会话里，用这个扩展就可以让百变怪跟着鼠标穿过应用窗口。扩展面向 GNOME Shell 45 至 51，使用贴纸画风。KDE Plasma、Sway 等其他 Wayland 桌面无法加载 GNOME 扩展。

## 安装

1. 在终端运行 `gnome-shell --version` 确认版本，打开已下载的扩展 ZIP 所在目录。
2. 运行下方命令。如果下载的文件名不同，请把命令最后的文件名替换为实际名称。

   ```sh
   gnome-extensions install --force ./DittoCursor-GNOME.zip
   ```

3. 保存工作，注销并重新登录桌面，然后执行下方命令。也可以在 GNOME「扩展」里打开 Ditto Cursor。

   ```sh
   gnome-extensions enable ditto-cursor@onlylt.github.io
   ```

顶栏出现 **Ditto** 后，单击可以在十种形态中选择、调整大小、跟随速度和不透明度。关掉「显示桌宠」会暂停采样并隐藏角色。选项仅在当前会话内保留。

## 互动

双击随机变身，按住压扁、拖动拉长，右键分身、按下中键钻进泡泡。来回快速晃动会眼冒金星，静止约 13 秒会睡着。应用自行处理滚轮时，桌宠可能收不到滚动信号，可以在顶栏选择「翻个跟头」。特别短的点击也可能落在两次采样之间。

扩展只在用户会话中运行，锁屏时由 GNOME 停用。它读取指针坐标和三个鼠标按钮的状态，监听 Shell 收到的滚动信号。桌宠不获取键盘输入，不记录轨迹，不修改系统光标。无需管理员权限。

停止或移除扩展可分别运行以下两条命令。

```sh
gnome-extensions disable ditto-cursor@onlylt.github.io
gnome-extensions uninstall ditto-cursor@onlylt.github.io
```

## 开发与检查

从仓库根目录用 Node.js 22.7 或更高版本执行 `node --test companion/gnome/test.mjs`。测试覆盖输入、动作、图集尺寸、屏幕边缘和会话恢复，桌面合成效果仍须在 GNOME 会话中检查。

安装包的根目录包含 `metadata.json`、`extension.js` 和 `motion.js`。将仓库 `mini/assets/` 下的 `s0.png` 到 `s9.png` 放入 ZIP 内的 `assets/` 目录。无需单独安装 Node.js 即可使用扩展。

扩展遵循 GNOME 的[用户会话生命周期](https://gjs.guide/extensions/overview/anatomy.html#session-modes)和[指针查询接口](https://gnome.pages.gitlab.gnome.org/gnome-shell/shell/method.Global.get_pointer.html)。
