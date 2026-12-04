# Sentinel VPN — provider shortlist and due-diligence tracker

Research date: 2026-12-04  
Status: desk research only. No provider has been contacted, approved, contracted, or technically integrated.

## Executive recommendation

Start partner discussions with **WLVPN/VIPRE**, **PureVPN/PureWL**, and **ShieldApps**. They publicly describe white-label or OEM arrangements suitable for a branded product. Keep **ResellVPN/ResellPortal** as a price-transparent API benchmark, not the default choice until Windows integration, iOS availability, support, and branding terms are confirmed.

Do not choose a provider based only on marketing pages. Sentinel must obtain written answers, a test account, technical documentation, privacy evidence, and contract review before selecting one.

## Public pricing update (checked 2026-12-04)\n\n| Provider | Published wholesale price | Commercial notes |\n|---|---:|---|\n| **ResellVPN** | $1.75 monthly; $4.99 quarterly ($1.66/mo); $9.49 six-month ($1.58/mo); $17.99 annual ($1.50/mo) | No setup or platform fee; prepaid wallet; volume discounts advertised. One account supports up to 10 simultaneous devices. Ready-made branded Windows/Mac/Android apps; iPhone app is stated as coming soon, so do not assume iOS availability. 32 servers in 19 countries advertised.\n| **Vox VPN** | $1.49 per active user/month for 1–999; $0.89 for 1,000–24,999; lower tiers at higher volumes | No long-term contract; prepaid credit. Demo credit advertised at $14.90 for 10 users for one month. The pricing applies to all active users in the volume tier, not progressive bands. API returns WireGuard/AmneziaWG configurations; Sentinel would need to build the client experience.\n| **ShieldApps** | Quote only | Per-license tiers; vendor says no monthly minimum or revenue share. Exact written offer required.\n| **WLVPN** | Quote only | Reseller account/API and Windows SDK documented; price and minimum commitment not public.\n| **PureVPN / PureWL** | Quote only | White-label and SDK/API models; price and minimum commitment not public.\n\n**Illustrative provider cost only (USD, before tax, payment fees, support and FX):**\n\n| Active users | ResellVPN monthly | Vox VPN (1–999 tier) |\n|---:|---:|---:|\n| 25 | $43.75 | $37.25 |\n| 50 | $87.50 | $74.50 |\n| 100 | $175.00 | $149.00 |\n| 250 | $437.50 | $372.50 |\n| 500 | $875.00 | $745.00 |\n\nAt 1,000 Vox active users, the advertised tier becomes $890/month in total ($0.89 × 1,000), subject to its billing definition and prepaid terms. These figures are provider wholesale estimates, not total operating costs or guaranteed quotes.\n\n## Candidate comparison

| Candidate | Publicly described offer | Useful fit for Sentinel | Important unknowns / risks |
|---|---|---|---|
| **WLVPN / VIPRE** — https://wlvpn.com/ | OEM/white-label VPN, SDKs and APIs, reseller dashboard, WireGuard, kill switch and split tunneling; advertises 3,000+ servers in 110+ countries. | Strong apparent fit for integrating a branded VPN into an existing Windows product. Its page explicitly discusses integrating into an existing app and SDKs for major desktop/mobile platforms. | Partner pricing, minimum commitments, Windows SDK/API details, licensing, data-processing terms, audit evidence, support SLA, and whether Sentinel can own the full UI and customer relationship. |
| **PureVPN / PureWL** — https://www.purevpn.com/vpn-reseller/ | Distributor, private-label and API partner models; advertises white-label apps, SDK access, reseller dashboard, 6,500+ servers in 88+ countries and partner support. | Strong candidate for a mature provider with several integration models and a large advertised network. | Exact PureWL product terms, API/SDK access, costs, minimum volume, Windows integration model, customer support split, logging evidence and contract terms need written confirmation. |
| **ShieldApps** — https://shieldapps.com/vpn-white-label/ | Branded VPN application, licensing API, per-device licensing; publicly lists Windows, macOS, iOS and Android and says it can bundle VPN and antivirus products. | Potentially useful if a ready-made branded client is faster than a custom integration. | Validate actual app ownership/customization, network operator identity, protocol and kill-switch implementation, independent privacy/security evidence, per-device economics, and whether a Sentinel Windows client can embed or control it. |
| **ResellVPN / ResellPortal** — https://www.resellvpn.com/vpn-api | REST API, WireGuard/OpenVPN configuration provisioning, advertised wholesale rate from $1.75 per monthly account, no platform fee; lists 32 servers in 19 countries. | Useful low-cost API and unit-economics benchmark; test mode is advertised. | Not clearly equivalent to a fully branded embedded Sentinel client. Public page says iPhone app is coming soon; confirm current iOS support, Windows SDK/client branding, support, capacity, and exact abuse/retention practices. |
| **Vox VPN** — https://vox-vpn.com/white-label-vpn | White-label API, WireGuard/AmneziaWG configuration issuance, per-active-account billing and pilot access advertised. | Interesting API-first technical alternative and possible pilot. | Smaller/less established public footprint; verify legal entity, network capacity, independent audits, uptime, support, data processing and customer references. |

## Public source notes

- WLVPN describes OEM partnerships, SDK/API access, WireGuard, kill switch, reseller dashboard, and a global network. Source: https://wlvpn.com/
- PureVPN describes reseller, private-label and API partner paths, branded apps, SDKs and partner support. Source: https://www.purevpn.com/vpn-reseller/
- ShieldApps describes white-label branded apps, licensing API and per-device licensing; its claims require independent verification. Source: https://shieldapps.com/vpn-white-label/
- ResellVPN publishes $1.75 monthly, $4.99 quarterly, $9.49 six-month and $17.99 annual wholesale prices, plus prepaid-wallet and volume-discount terms. Source: https://resellvpn.com/vpn-api\n- Vox VPN's partner API publishes $1.49 per active user/month for 1–999 accounts, then lower volume tiers, with prepaid credit and a $14.90 demo credit. Source: https://vox-vpn.com/partner-api
- Vox describes API-issued WireGuard/AmneziaWG configurations and a pilot model. Source: https://vox-vpn.com/white-label-vpn

Provider statements above are vendor claims, not independent validation or an endorsement.

## Questions to send every candidate

### Commercial
1. Do you accept a small software vendor launching a new Windows cybersecurity product?
2. What are setup fees, monthly minimums, prepaid balances, per-active-user/device costs, bandwidth limits, and volume tiers?
3. Can we set our own retail price and bundle VPN with Sentinel Pro, while also selling it separately?
4. What are refund, chargeback, tax/VAT, currency, renewal, and termination terms?
5. Are there exclusivity, branding, geographic, or minimum-subscriber requirements?

### Product and integration
1. Is there a supported Windows SDK or API for integrating connection, disconnect, status, server selection, and diagnostics into Sentinel's own WPF UI?
2. Can Sentinel manage WireGuard tunnels directly through a documented, supported integration, or must users launch a separate branded client?
3. Are signed installers, auto-updates, silent enterprise deployment, and unattended upgrades supported?
4. Are IPv4 and IPv6 both tunnelled? How are DNS, DNS leaks, IPv6 leaks, reconnects, sleep/resume, and network changes handled?
5. Is a real fail-closed Kill Switch available and independently testable?
6. Can we select server locations and retrieve live health/load/latency information?
7. What platforms are supported today, especially Windows 10/11, iOS and Android?
8. Can we obtain a sandbox/test tenant and technical documentation before committing?

### Security and privacy
1. Identify the legal entity operating the VPN network and every relevant subprocessor.
2. Provide the exact logging policy and retention periods, including account records, source IP, timestamps, assigned IP, traffic volume, DNS and abuse-prevention records.
3. Provide independent audit reports, penetration-test summaries, security certifications, and incident-response commitments.
4. Where are account data and support records stored? What are the transfer mechanisms and data-processing terms for EU/Swiss users?
5. How are WireGuard private keys generated, stored, rotated and revoked? Can private keys remain on the user's device?
6. What is the abuse-notice process and who handles law-enforcement requests?
7. Can you contractually prohibit traffic inspection, advertising, resale of browsing data, and undisclosed logging?

### Operations and customer support
1. Who handles L1 support, outages, abuse complaints, refunds and security incidents?
2. What uptime/availability commitment and incident-notification SLA are offered?
3. What status page, network monitoring, escalation path and service credits exist?
4. Can Sentinel export or delete user and subscription data if the partnership ends?

## Sentinel evaluation scorecard

Score each candidate from 0 to 5 only after evidence is received.

| Criterion | Weight |
|---|---:|
| Windows integration quality and API/SDK maturity | 25% |
| Privacy, logging transparency and independent security evidence | 25% |
| Commercial viability at low initial volume | 15% |
| Kill Switch, DNS/IPv6 leak protection and reliability | 15% |
| Coverage, performance and gaming suitability | 10% |
| Support, SLA and exit/data-portability terms | 10% |

**Hard fail:** unclear network operator; refusal to provide data-processing terms; unverifiable logging claims; no supported Windows integration; unsafe Kill Switch behavior; undisclosed subcontractors; or contract terms that prevent Sentinel from meeting its privacy commitments.

## Initial outreach email

Subject: White-label VPN partnership inquiry — Sentinel for Windows

Hello,

We are developing Sentinel, a Windows cybersecurity and gaming utility, and are evaluating an infrastructure partner for an optional, branded VPN service.

Our preferred model is to keep the Sentinel user experience and customer relationship in our product while your team operates the VPN network and provides a supported Windows SDK/API or white-label integration.

Could you please share:
- Your OEM/white-label/API options for Windows 10/11;
- Setup fees, minimum commitments and per-active-user/device pricing;
- Supported protocols, countries, Kill Switch and DNS/IPv6 leak protections;
- Technical documentation and access to a sandbox or pilot;
- Your privacy/logging policy, independent audit evidence and data-processing agreement;
- Support, uptime and incident-notification terms.

We are at an early product-development stage and would like to validate the technical and commercial fit before selecting a partner.

Best regards,  
Sentinel Team

## Next actions

1. Request written proposals and sandbox access from WLVPN, PureVPN/PureWL and ShieldApps.
2. Request an API/price sheet from ResellVPN as a low-cost benchmark; optionally approach Vox as an API-first alternative.
3. Compare written offers using the scorecard; do not make a selection until privacy, security and integration gates pass.
4. Build a small non-production Windows integration spike only after a provider grants documented test access.
5. Obtain legal review of the provider agreement, privacy notice, customer terms, VAT/tax and consumer cancellation obligations before any sale.

## Current decision

No outreach has been sent and no provider has been selected. This document is a research shortlist and an outreach pack, not a claim of partnership or endorsement.
