<h1 align="center">NETWATCH // 生活情报终端</h1>

<p align="center">
  <img src="https://img.shields.io/badge/React-19-61DAFB?style=flat-square&logo=react" />
  <img src="https://img.shields.io/badge/TypeScript-5-3178C6?style=flat-square&logo=typescript" />
  <img src="https://img.shields.io/badge/Vite-8-646CFF?style=flat-square&logo=vite" />
  <img src="https://img.shields.io/badge/Tailwind-3-06B6D4?style=flat-square&logo=tailwindcss" />
  <img src="https://img.shields.io/badge/Electron-33-47848F?style=flat-square&logo=electron" />
  <img src="https://img.shields.io/badge/License-MIT-green?style=flat-square" />
</p>

<p align="center">
  一个赛博朋克风格的桌面生活情报终端，集成实时热搜、天气监测、待办管理与系统监控。<br/>
  支持一键打包为 Windows 可执行文件。
</p>

<br/>

## 预览

```
┌──────────────────────────────────────────────────┐
│  [NΞT]  PUBLIC LIFE TERMINAL    SYS TIME 23:47   │
│         STREET NODE 07        2026.06.02 TUE     │
├──────────────────────────────────────────────────┤
│  ▓▓▓▓▓▓▓▓▓▓▓▓▓▓░░░░░░░ CPU 78%                 │
│  ▓▓▓▓▓▓▓▓▓▓░░░░░░░░░░░ MEM 55%                 │
│  ▓▓▓▓▓░░░░░░░░░░░░░░░░ NET 28%                 │
├──────────────────┬───────────────────────────────┤
│  今日待办队列     │  当前热搜情报流               │
│  > 补充咖啡因    │  01 [SOCIAL] 某顶流深夜发文   │
│  > 完成周报      │  02 [TECH]  国产大模型新突破   │
│                  │  03 [MEME]  打工人请假大赛     │
│  天气信号        │                               │
│  ┌──┐ 28°C       │  ▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓▓     │
│  │☀│ 晴空        │  █░░░░░░░░░░░░░░░░░░░░░░     │
│  └──┘ HUM 45%    │  ░░░░░░░░░░░░░░░░░░░░░░░     │
│  数据波形 ～～～  │  ░░░░░░░░░░░░░░░░░░░░░░░     │
├──────────────────┴───────────────────────────────┤
│  SYS_MESSAGE: 城市不会睡着，只会切换成夜间模式    │
└──────────────────────────────────────────────────┘
```

<br/>

## 功能

| 模块 | 说明 |
|------|------|
| **矩阵雨背景** | Canvas 渲染 Matrix 风格动态背景，赛博感拉满 |
| **启动动画** | 终端式逐行打字引导，模拟系统初始化 |
| **状态栏** | 实时时钟（十进制 + 十六进制）、日期、下班倒计时 |
| **系统监控** | CPU / MEM / NET 模拟波动仪表条 |
| **热搜情报流** | 自动轮播微博 / B站 / 抖音 / 小红书，点击跳转原平台 |
| **全平台搜索** | 一键在四大平台搜索关键词 |
| **天气信号** | Open-Meteo API 实时天气 + AQI，支持浏览器自动定位 |
| **待办队列** | 增删改查 + 双击编辑，localStorage 持久化 |
| **数据波形** | Canvas 实时波形可视化 |
| **随机弹窗** | 赛博风格系统提示，随机间隔弹出 |
| **底部格言** | 打字机效果循环展示系统语录 |

<br/>

## 快速开始

### 环境要求

- [Node.js](https://nodejs.org/) >= 18
- Windows 10/11（打包 EXE 需要）

### 安装 & 运行

```bash
# 克隆仓库
git clone https://github.com/your-username/cyber-life-terminal.git
cd cyber-life-terminal

# 安装依赖
npm install

# 启动浏览器开发模式
npm run dev

# 启动 Electron 桌面窗口
npm run dev:electron
```

### 打包 EXE

```bash
# Windows 下双击运行
build-exe.bat

# 或手动执行
npm run build
npx electron-packager . "NETWATCH" --platform=win32 --arch=x64 --out=release --overwrite
```

打包完成后，EXE 位于 `release/NETWATCH-win32-x64/NETWATCH.exe`。

<br/>

## 技术栈

- **前端框架** — React 19 + TypeScript 5
- **构建工具** — Vite 8
- **样式方案** — Tailwind CSS 3 + 纯 CSS（600+ 行赛博风格手写样式）
- **桌面封装** — Electron 33
- **天气数据** — [Open-Meteo](https://open-meteo.com/)（免费，无需 API Key）
- **热搜数据** — 通过 Vite 代理转发到 [vvhan.com](https://api.vvhan.com)，失败时自动使用本地备用数据

<br/>

## 项目结构

```
.
├── electron/
│   ├── main.cjs          # Electron 主进程
│   └── preload.cjs       # 预加载脚本
├── src/
│   ├── App.tsx           # 全部组件与业务逻辑
│   ├── main.tsx          # React 入口
│   ├── index.css         # 全局赛博朋克样式
│   └── vite-env.d.ts     # 类型声明
├── index.html
├── package.json
├── vite.config.ts
├── tailwind.config.js
├── tsconfig.json
└── build-exe.bat         # 一键打包脚本
```

<br/>

## License

[MIT](LICENSE)
