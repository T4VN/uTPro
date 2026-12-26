# <img width="50" height="50" alt="Logo" src="https://docs.utpro.dev/screenshots/uTPro/logo-utpro.png" /> uTPro – Umbraco Turbo Pro

**For developers, by developers**

A production-ready **Starter Kit** that accelerates website development on the **Umbraco** platform. Enterprise-grade architecture, performance, SEO, and security — out of the box.

[![Umbraco 17](https://img.shields.io/badge/Umbraco-17-3544B1)](https://umbraco.com)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE.md)
[![Docs](https://img.shields.io/badge/Docs-docs.utpro.dev-f6821f)](https://docs.utpro.dev)

---

## Quick Start

```bash
git clone https://github.com/T4VN/uTPro.git
cd uTPro
# Configure the database in uTPro/Project/uTPro.Project.Web/appsettings.json
dotnet run --project uTPro/Project/uTPro.Project.Web/uTPro.Project.Web.csproj
# Open /umbraco and complete the Umbraco installation
# Import data via uSync in backoffice
```

> 📖 **Full guide**: [docs.utpro.dev/2-Setup/](https://docs.utpro.dev/2-Setup/)

---

## Highlights

| | Feature |
|---|---|
| 🏗️ | Modular .NET architecture (Common / Extension / Foundation / Feature / Project) |
| ⚡ | Browser and sitemap caching, WebOptimizer, WebMarkupMin, Brotli/GZip |
| 🔍 | Open Graph, JSON-LD, hreflang, canonical, sitemap.xml, robots.txt |
| 🔒 | Security headers, HSTS, request limits, Data Protection key rotation |
| 🌐 | Multilingual with cookie-based language memory |
| 🧩 | Block Grid with live preview, reusable Top/Bottom components |
| 📊 | Backoffice dashboard, URL Viewer, SEO Audit, File Manager, Job Monitor |

---

## Screenshots

![Dashboard](https://docs.utpro.dev/screenshots/uTPro/readme-dashboard.png)

![Block Preview](https://docs.utpro.dev/screenshots/uTPro/readme-block-preview-live.png)

---

## Documentation

Full documentation at **[docs.utpro.dev](https://docs.utpro.dev)**

| Topic | Link |
|-------|------|
| Getting Started | [docs.utpro.dev/getting-started/](https://docs.utpro.dev/getting-started/) |
| Setup | [docs.utpro.dev/2-Setup/](https://docs.utpro.dev/2-Setup/) |
| Project Structure | [docs.utpro.dev/3-Project-Structure/](https://docs.utpro.dev/3-Project-Structure/) |
| Configurations | [docs.utpro.dev/4-Configurations/](https://docs.utpro.dev/4-Configurations/) |
| Developer Reference | [docs.utpro.dev/9-Developer-Reference/](https://docs.utpro.dev/9-Developer-Reference/) |

---

## Contact

- 📧 [support@t4vn.com](mailto:support@t4vn.com)
- 🌐 [t4vn.com](https://t4vn.com)

---

## License

The source code in this repository is **free and open source** under the [MIT License](LICENSE.md) - customize and extend it freely.

The starter kit also installs `uTPro.Feature.*` packages from NuGet. Each package has its own license, and most are proprietary under an End User License Agreement (EULA). Check the license on the package's NuGet page before you redistribute or modify it.
