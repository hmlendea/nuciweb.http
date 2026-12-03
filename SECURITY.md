# Security Policy

This security policy describes how security vulnerabilities are managed in the NuciWeb.HTTP library, a lightweight .NET library for HTTP and network utilities. Security reports are investigated privately, and coordinated disclosure is practised to ensure appropriate remediation before public disclosure.

## 📑 Table of Contents

- [Supported Versions](#-supported-versions)
- [Reporting a Vulnerability](#-reporting-a-vulnerability)
- [Scope](#-scope)
- [Disclosure Policy](#-disclosure-policy)
- [Automated Security Scanning](#-automated-security-scanning)
- [Safe Harbour](#-safe-harbour)

## 🛡️ Supported Versions

Use this table to indicate which project versions currently receive security maintenance.

| Version | Distribution Channel | Supported |
|---------|--------------------|-----------|
| Latest version | NuGet | ✅ |
| Latest version | GitHub Releases | ✅ |
| Preceding versions | Any distribution channel | ❌ |

## 🚨 Reporting a Vulnerability

Please do not disclose suspected vulnerabilities publicly before maintainers have had an opportunity to validate and remediate them.

To report a vulnerability:
- [GitHub Security Advisories](https://github.com/hmlendea/nuciweb.http/security/advisories)
- Contact the maintainers directly

## 📌 Scope

The subsequent report categories are in scope for this repository:
- Vulnerabilities in the NuciWeb.HTTP library code
- Security issues affecting the public API and functionality
- Dependency vulnerabilities that impact library security

The subsequent categories are out of scope unless explicitly stated to the contrary:
- Security issues in applications using this library
- Vulnerabilities in third-party dependencies that do not affect this library
- General .NET runtime or framework vulnerabilities

## 📢 Disclosure Policy

This project follows coordinated disclosure:
1. Vulnerabilities are investigated privately.
2. A remediation plan is prepared and validated.
3. Public disclosure is published after a fix, mitigation, or agreed risk decision is available.
4. Credit is attributed in accordance with reporter preference and project policy.

## 🔍 Automated Security Scanning

This repository runs automated security scans on pushes and pull requests targeting `master`, and on a weekly schedule. The scan includes:
- **Vulnerable dependency detection** through `dotnet list package --vulnerable --include-transitive`
- **CodeQL analysis** for the C# source after a successful build

Results are published to the [Security](https://github.com/hmlendea/nuciweb.http/security) tab and the [Actions](https://github.com/hmlendea/nuciweb.http/actions/workflows/security.yml) workflow page.

## 🧾 Safe Harbour

If your research is conducted in good faith, confined to authorised scope, and disclosed responsibly, the maintainers will not pursue action for policy-compliant activity.
