# Sentinel VPN — roadmap proposal (P2)

Status: proposed product direction, not implemented and not part of the current MVP.

## Product intent

Offer an optional VPN module inside the Sentinel desktop experience. It complements (but does not replace) endpoint protection, Windows Firewall controls, or safe browsing practices. The antivirus, local monitoring, and core security work remain the priority.

## Proposed user-facing scope

- Connect / disconnect with a clear connection state.
- Server selection by country and, where available, city.
- WireGuard as the first protocol candidate, subject to provider and platform validation.
- Kill Switch that prevents unintended direct traffic if the tunnel drops.
- DNS leak protection and explicit status indicators.
- Reconnect behavior, diagnostics, and a visible troubleshooting view.
- Gaming profile that favors stable latency and lets the user choose a nearby server; never promise lower ping.
- Clear display of selected exit country, assigned public IP, protocol, and connection duration.

## Architecture options to evaluate

1. **Integrate an established VPN provider (preferred first evaluation):** provider operates the network and infrastructure; Sentinel integrates a documented, supported client/API or SDK. This reduces operational burden but creates dependency, commercial, privacy, and branding constraints.
2. **White-label/reseller arrangement:** Sentinel-branded plans backed by a specialist provider. Validate contract, support ownership, data processing, server coverage, audit rights, and exit strategy.
3. **Operate our own WireGuard fleet (later only):** maximum control but requires global server operations, IP reputation management, abuse handling, patching, capacity planning, monitoring, incident response, and 24/7 support. Not appropriate for the MVP.

Do not implement a proprietary VPN protocol. Use established, independently reviewed protocols and maintained implementations.

## Non-negotiable privacy and security gates

- Publish a precise, technically truthful logging and retention policy; do not claim "no logs" unless independently verified and contractually enforceable.
- Document what the provider can observe, including account metadata, connection timestamps, source IP, assigned IP, traffic volume, and DNS handling.
- No traffic inspection, content collection, or sale of browsing data.
- Encrypt account and control-plane traffic; protect credentials and keys using OS-backed secure storage.
- Fail closed when Kill Switch is enabled; test IPv4, IPv6, DNS, sleep/resume, network changes, tunnel failure, and uninstall behavior.
- Do not silently alter Windows Firewall, routes, DNS, or adapter settings. Explain changes, obtain consent, and restore the prior state.
- No kernel driver or custom network filter in the initial integration unless a separate security review approves a well-maintained provider component.
- Independent security assessment, provider due diligence, abuse process, and privacy/legal review before public launch.
- Respect local laws and provider terms; VPN does not make illegal activity lawful or guarantee anonymity.

## Gaming and compatibility acceptance tests

- Measure latency, jitter, packet loss, throughput, and reconnect time against the direct connection across representative games and regions.
- Verify anti-cheat compatibility with supported games; never bypass or modify anti-cheat.
- Test voice chat, game launchers, downloads, streaming/OBS, and split-tunnel behavior if offered.
- Split tunneling is disabled by default until its security and leak behavior are thoroughly tested.
- Kill Switch must prevent unintended direct traffic during tunnel loss when enabled; document any platform limitations.
- No claim of "faster gaming" unless repeatable measurements support it.

## Commercial and operational gates

- Model provider wholesale cost, bandwidth pricing, taxes, payment fees, support, refunds, and abuse handling before setting subscription prices.
- Compare a bundled entitlement against an optional add-on; do not let VPN subscription subsidize or compromise free baseline protection.
- Confirm server locations, capacity, uptime commitments, incident notifications, data processing terms, and independent audit evidence.
- Define a support and outage process before selling access.

## Delivery sequence

1. Research providers and SDK/API terms; compare privacy, cost, coverage, platform support, and audit evidence.
2. Build a non-production technical spike using a provider-supported integration.
3. Implement a standalone connection state and diagnostics view without changing system networking.
4. Add consent-based tunnel lifecycle, secure credential storage, and Kill Switch with comprehensive leak tests.
5. Run gaming, streaming, anti-cheat, sleep/resume, IPv6/DNS and failure-injection tests.
6. Complete legal, privacy, security, and commercial reviews.
7. Launch as an optional P2 module only after all gates pass.

## Current status

No VPN code, VPN provider, server fleet, subscription entitlement, or networking driver has been selected or implemented. This document records the proposed direction only. Sentinel's current development priority remains the core Windows service, trustworthy monitoring, and defensive protection described in the V3 requirements.
