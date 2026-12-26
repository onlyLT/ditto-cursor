# Ditto Cursor · 百变怪桌面伙伴

一只跟着鼠标跑的百变怪。急转弯时，它的脑袋先转，身体和尾巴再追上来。双击试试，看看这次会变成谁。

![百变怪的跟随、弹跳、分身、泡泡、拉伸、休息动作与十种形态](docs/preview.png)

## 下载

| 版本 | 使用方式 |
| --- | --- |
| [Windows 桌面版 · DittoCursor.exe](https://github.com/onlyLT/ditto-cursor/raw/refs/heads/main/downloads/DittoCursor.exe) | 双击运行，免安装。百变怪在桌面和其他应用上方跟随，点击会穿透到下方窗口。 |
| [离线网页版 · ditto-playground.html](https://github.com/onlyLT/ditto-cursor/raw/refs/heads/main/downloads/ditto-playground.html) | 保存后用浏览器打开，在像素游乐场里试玩，查看逐帧动作图鉴。 |

桌面版只需一个 EXE，无需管理员权限，无需联网。单击任务栏通知区域的百变怪图标，或再次打开程序，就能选择 **贴纸、立体、像素** 三种画风，调整大小、透明度和跟随速度。右键托盘图标可以变回原形、暂停或退出。

**隐藏光标后，按 Ctrl + Alt + F8 恢复。** 隐藏默认关闭，只在本次运行中有效。开启后，小菱形标出真实点击位置，暂停或退出时恢复系统光标。详见[桌面设置与使用说明](desktop/README.md)。

## 试试这些动作

| 鼠标操作 | 百变怪的反应 |
| --- | --- |
| 移动、急停 | 转身追赶，停下后轻轻回弹 |
| 单击、双击 | 弹跳冒爱心、随机变身 |
| 右键、按下滚轮 | 分身合体、钻进泡泡 |
| 长按、拖拽 | 被压扁、拉成果冻 |
| 滚动、快速来回摇晃 | 翻跟头、眼冒金星 |
| 停下约 13 秒 | 打瞌睡，轻轻移动即可唤醒 |

打开「场景道具」，去碰一碰草莓、星星、蘑菇和蝴蝶。加上原形，一共有十种形态。

## 手机触摸体验

用浏览器打开 [mini/index.html](mini/index.html) 即可体验贴纸版的触摸动作。轻点弹跳，长按压扁，手指拖动时百变怪会跟过来，快速上下滑动能翻滚。双击随机变身，也可在图鉴里直接选择形态。

小红书小工具版本使用同一套 H5 文件，互动范围限于页面内。将 `mini` 目录的**内容**压缩为 ZIP，确保入口 `index.html` 在压缩包根目录。图集已放在 `mini/assets`，无需网络请求或设备权限。

## 从源码运行

在仓库根目录打开 Windows PowerShell。使用 .NET Framework 4.x 自带的 C# 编译器和 WinForms，以下命令会执行检查，并在仓库根目录生成 `DittoCursor.exe`。

```powershell
.\desktop\build.ps1 -Test -Output .\DittoCursor.exe
```

网页版直接打开 `dist/index.html` 即可。使用 Node.js 22 运行 `node test/smoke.cjs` 检查交互，运行 `node offline.cjs` 在仓库上一级生成单文件「百变怪游乐场.html」。

<details>
<summary>下载文件的 SHA-256 校验值</summary>

```text
6ec2a62c6fce233eb018af24db30f03a29a25fb1ddb8393ba4737af4b4db7010  DittoCursor.exe
ffa3c8dfe623b0843768af2db8bb7de1d789afc480887ac6f8a8bc700c1c9591  ditto-playground.html
```

</details>

## 致谢与声明

鼠标互动的灵感来自 [Cat Cursor](https://cat-cursor-xi.vercel.app/)。本项目为非官方同人作品，与宝可梦官方无关联。宝可梦角色、名称和商标等权利归各自权利人所有。

网页版使用 [Fusion Pixel Font](https://github.com/TakWolf/fusion-pixel-font) 字形子集，随附 [SIL Open Font License 1.1](dist/fonts/LICENSE.txt)。
