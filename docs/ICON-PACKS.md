# ICON-PACKS · 图标包

Atrium 支持导入图标包：一套图片替换 Dock 上的应用图标、开始菜单与启动台里的应用图标，以及 Dock 自己的几个入口。一个图标包是 `%LOCALAPPDATA%\Atrium\Icons\` 下的一个文件夹；设置中心负责导入、启用与移除，Core 负责匹配和解码。

本文描述格式与匹配规则；实现见 [`native/core/shell/icon_pack.h`](../native/core/shell/icon_pack.h)、[`native/core/shell/icon_pack.cpp`](../native/core/shell/icon_pack.cpp)。

## 1. 目录

```text
Icons/
  MyPack/
    pack.json          可选
    chrome.png
    wechat.png
    dock/
      start.png
      launchpad.png
      tray.png
      notifications.png
      stacks.png
```

- 文件夹名就是图标包的 id，保存为设置的 `iconPack`。只允许普通文件夹名：不含 `\ / :`、不以 `.` 开头、最长 64 个字符。
- 图片可以放在任意子文件夹（最深 3 层）；匹配只看文件名。
- `dock/` 下的图片按文件名对应 Dock 入口。

## 2. 两种包

### 2.1 松散包（没有 pack.json）

文件夹里的每张图片按**文件名**匹配应用：`chrome.png` 匹配 `chrome.exe`、显示名 “Chrome” 或 AUMID。适合直接拿一套按程序名命名的图片来用。

`dock/<入口>.png` 对应 Dock 入口；入口名见 §4。

### 2.2 pack.json

```json
{
  "schema": 1,
  "name": "My Pack",
  "version": "1.0.0",
  "author": "…",
  "icons": [
    { "file": "chrome.png", "apps": ["chrome.exe", "Google Chrome", "Chrome.AUMID"] },
    { "file": "wechat.png", "apps": "WeChat" }
  ],
  "dock": {
    "start": "dock/start.png",
    "launchpad": "dock/launchpad.png",
    "tray": "dock/tray.png",
    "notifications": "dock/notifications.png",
    "stacks": "dock/stacks.png"
  }
}
```

- `schema`：格式版本，目前为 `1`；更高版本会被拒绝（提示新版本 Atrium）。
- `name`：显示名；缺失时用文件夹名。
- `icons[].file`：包内相对路径，必须是图片扩展名。
- `icons[].apps`：字符串或字符串数组，每项会同时按 AUMID、程序名、显示名和快捷方式名参与匹配。
- `icons[].apps` 省略时，用文件名（去扩展名）匹配。
- `dock` 的键见 §4；值同样是包内相对路径。
- 清单里没写到的图片仍按松散包规则匹配；清单写到的匹配优先。

## 3. 匹配规则

Core 依次尝试下列身份，命中即停：

1. AUMID（完整，再退到 `!` 之前的包族名）
2. 快捷方式 / 固定项路径（完整路径、文件名、去扩展名）
3. 显示名
4. 可执行文件（完整路径、文件名、去扩展名）

快捷方式和显示名排在可执行文件之前：一个网页应用可能运行在 Chrome 里，包为它单独画的图标（按快捷方式或名字）不应被 Chrome 的图标抢占；只有都没有命中时才按可执行文件匹配。

比较前统一做**折叠**：名称与 AUMID 转小写并去掉所有空白；路径转小写并把 `/` 写成 `\`。因此 `Google Chrome`、`googlechrome`、`Google  Chrome` 等价，`chrome.exe` 与 `chrome` 也能互相匹配（都会归到 `chrome` 这一 token）。

同一张图片被多个应用命中、或多个图片命中同一个 token 时，**先找到的生效**：清单条目按出现顺序，松散图片按路径排序。

## 4. Dock 入口

| 键 | 入口 |
| --- | --- |
| `start` | 开始菜单标志 |
| `launchpad` | 启动台入口 |
| `tray` | 托盘入口 |
| `notifications` | 通知入口 |
| `stacks` | 文件堆栈入口 |

以下入口不参与图标包，它们由 Atrium 实时绘制：状态圆环（电量、Wi-Fi、音量）、输入法字母、正在播放的律动条、显示桌面细线。悬停放大、运行指示点、未读角标和提醒高亮在替换后仍然有效。

## 5. 图片

- 支持 `.png`、`.ico`、`.jpg`/`.jpeg`、`.webp`、`.bmp`、`.gif`、`.tif`/`.tiff`；不支持 SVG（报错保留系统图标）。
- 单张 ≤ 8 MiB，整包 ≤ 64 MiB，应用图标 ≤ 400 张。
- 多帧（ICO、GIF）取最大的一帧；JPEG 按 EXIF 方向转正。
- 图片按原比例缩放、居中放进正方形，**不裁切**；透明区域保留。
- 四角和外圈都不透明的正方形图片会套用 Atrium 的 G3 圆角遮罩，与其他图标一致。
- 用固定尺寸解码（Dock 图标约为图标边长 × 放大倍数，开始菜单为最大档图标，启动台为当前网格图标），按需读取并缓存。

## 6. 安全与回退

- 清单里的路径必须是包内相对路径；绝对路径、盘符、UNC、`..` 以及控制字符都会被忽略。
- 缺失、损坏、超限的图片被跳过；整个包没有可用图片时导入失败并给出原因。
- 启用的包被删除或损坏时，Core 记录日志并回退到 Windows 图标，不阻塞界面。
- 图标包由用户提供；Atrium 不随安装包分发第三方图标素材。

## 7. 缓存

Core 用一个 revision 标记当前包，任何换包或重新加载都会自增：

- Dock 的应用图标 worker 把它放进图标来源签名，换包时重新读取；
- `AppCatalog` 清空图标缓存并自增 generation，开始菜单与启动台的画布缓存键随之改变；
- Dock 自带入口在每次重新布局时按新 revision 取图。

图片本身按（路径、尺寸、文件时间）缓存，最多 256 张 / 24 MiB，超出按最近最少使用逐出。
