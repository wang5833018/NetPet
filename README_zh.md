<div align="center">

# 🐾 NetPet

**Windows 透明玻璃桌面双路 IP 防泄漏监控 & 互动像素桌面小宠物**

*实时监测普通出口与自定义专线（默认 Antigravity）的真实归属地、IP 纯净度与原生性，双击即可一键化身为可爱桌面小宠物。*

[![License: MIT](https://img.shields.io/badge/License-MIT-emerald.svg)](LICENSE)
[![Art: CC BY 4.0](https://img.shields.io/badge/Pixel%20Art-CC%20BY%204.0-sky.svg)](ASSETS_LICENSE.md)
[![Platform: Windows 10/11](https://img.shields.io/badge/Platform-Windows%2010%2F11-blue.svg)](#快速开始)
[![Runtime: .NET 4.8 Zero-Deps](https://img.shields.io/badge/.NET%20Framework-4.8%20%E9%9B%B6%E4%BE%9D%E8%B5%96-purple.svg)](#快速开始)

[English](README.md) · [简体中文](README_zh.md) · [`llms.txt` (AI Agent 索引)](llms.txt) · [MCP & Agent Skill](skills/netpet-ip-guard/SKILL.md)

<br/>

![NetPet Interactive Morph Demo](docs/demo-morph.gif)

*双击玻璃监控卡片任意位置，瞬间切换为像素桌面小宠物；触犯地理围栏立即变红预警。*

<br/>

![NetPet Showcase](docs/pets-showcase.png)

</div>

---

## 核心特性

- **双路出口实时同屏**：同时监测 **普通访问出口**（公网 IP、内网 IP、国家/城市/ISP、Cloudflare 节点、延迟）与 **自定义分流专线探针**（默认：`Antigravity` -> `https://antigravity.google/` 与 `googleapis.com/generate_204`）。
- **可配置地理围栏红警（默认 `["CN"]`）**：任意一路落入告警国家/地区列表时，玻璃卡片、托盘图标与宠物项圈立即切换为 **高危红色预警** 并弹出系统通知。
- **TUN / 系统代理防漏探测 (`BlockProbeWithoutProxy`)**：
  - 实时识别 Windows 系统代理与虚拟网卡 TUN（`Clash` / `Mihomo` / `Sing-box` / `Wintun` / `WireGuard` 等）。
  - **未检测到代理/TUN 时自动暂停自定义端点探测**，降低开机或代理意外退出时的直连暴露风险。
  - 自动检测 **跨国分流**（普通访问与专线在不同国家）以及 **独立家宽分流**。
- **6 行 IP 风控与原生性体检抽屉**：展开任意路由即可查看：
  1. **IP 类型**（住宅家宽 / 机房数据中心 / 代理 VPN）
  2. **风控评分**（百分比 + 5 点可视化风险条）
  3. **原生 IP 校验**（查询 RDAP/RIR `APNIC/ARIN/RIPE` 注册地与地理库一致性）
  4. **端点一键专项检测**（站点连通 + 204 API + 登录域 + 区域）
  5. **同 IP 共享人数估值**
  6. **十进制数字 IP**（默认脱敏显示，小眼睛切换并支持单击复制）
- **双击变身像素桌面小宠物 & 自定义宠物照片**：
  - 展示栏 **任意位置双击** 即可收缩为桌面小宠物；**双击宠物** 或点击底部状态胶囊随时变回完整卡片。
  - 内置 **6 套作者原创像素萌宠**（橘白猫、柯基、垂耳/胡萝卜兔、瓜子仓鼠、熊猫、卡皮巴拉），原创版权声明见 [`ASSETS_LICENSE.md`](ASSETS_LICENSE.md)。
  - 支持 **上传自家宠物照片** 自动生成圆形贴纸桌面宠物，附带 20 Hz 鼠标注视、轻抚飘爱心、定制气泡台词、鼠标穿透、玻璃透明度（30%/58%/76%/90%）与开机自启动。
- **AI Agent / 脚本 CLI 接口 (`--status --json`)**：支持命令行直接输出 JSON 状态快照与离线单元测试，方便集成到脚本、定时巡检或 AI Agent 工作流。

---

## 快速开始

### 方式一：Scoop 一行命令安装（推荐）
```powershell
scoop bucket add netpet https://github.com/wang5833018/NetPet
scoop install netpet/netpet
```

*（仓库内 [`packaging/winget/`](packaging/winget/) 同时附带标准的 WinGet 1.6.0 清单，可直接提 PR 收录至微软官方源。）*

### 方式二：下载预编译 Release
前往 [GitHub Releases](https://github.com/wang5833018/NetPet/releases) 下载 `NetPet-win-x64.zip`，解压后保持 `NetPet.exe` 与同级 `pets\` 文件夹在同一目录，双击 `NetPet.exe` 即可运行。

### 方式三：零依赖本地源码编译
无需安装 Visual Studio 或下载额外 SDK，直接调用 Windows 系统自带的 `.NET Framework 4.8` 编译器编译：

```powershell
git clone https://github.com/wang5833018/NetPet.git
cd NetPet
powershell -ExecutionPolicy Bypass -File .\build.ps1

# 启动桌面小组件
.\dist\NetPet.exe
```

---

## AI Agent 与 MCP 接入

可通过仓库内置的 [`skills/netpet-ip-guard/SKILL.md`](skills/netpet-ip-guard/SKILL.md) 与零依赖 Python stdio MCP 服务 [`skills/netpet-ip-guard/mcp_server.py`](skills/netpet-ip-guard/mcp_server.py)，直接为 Antigravity / Cursor / Claude Code 提供 `netpet_check_status` 工具，在执行敏感请求前自动核验 TUN/代理防漏与地理围栏状态。

---

## 自定义配置 (`config.json`)

在 `NetPet.exe` 同级目录放置或修改 `config.json`，即可自定义地理围栏国家代码及任意分流探针目标：

```json
{
  "AlertCountries": ["CN"],
  "ProbeName": "Antigravity",
  "ProbeUrl": "https://antigravity.google/",
  "ProbeApiUrl": "https://www.googleapis.com/generate_204",
  "ProbeIntervalSeconds": 60,
  "BlockProbeWithoutProxy": true,
  "PetMode": false,
  "PetPreset": "cat"
}
```

## 常见问题

**1. 开启“鼠标穿透”后怎么恢复操作？**  
在 Windows 右下角系统托盘（时间旁边）找到 **NetPet** 图标右键，取消勾选 **鼠标穿透** 即可。

**2. 开源版有哪些法律与合规保护？**  
源码采用 **MIT 协议**，6 套像素萌宠素材为作者 `wang5833018` 原创并按 **CC BY 4.0** 协议随项目发布；程序本身仅做只读网络可观测性与本地状态提示，不含任何代理核心或绕过工具。详情见 [`LICENSE`](LICENSE)、[`ASSETS_LICENSE.md`](ASSETS_LICENSE.md) 与 [`SECURITY.md`](SECURITY.md)。
