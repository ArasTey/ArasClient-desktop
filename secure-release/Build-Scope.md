# ArasClient — secure PattN desktop integration
The native GUI is from the user's local custom ArasClient tree (base 4e4b273).
PattN 64f9d389 is the source of ServiceLib and its configuration, models and
core lifecycle. Desktop visual bindings use one presentation adapter.

## Security boundary
The secure migration does not retain unencrypted VLESS/Trojan, opaque raw
profiles/outbounds/templates or unverified Aether. The previous stock
release automation is absent because it could reintroduce nonstock cores.
The binary packages selected for Linux x64 are pinned to official releases:
- XTLS Xray-core v26.11.9: https://github.com/XTLS/Xray-core/releases/tag/v26.11.9
- SagerNet sing-box 1.14.10: https://github.com/SagerNet/sing-box/releases/tag/v1.14.10

Do not bundle modified cores or unverified runtime dependencies. Other
platforms may compile but require their own verified core and actual run
before claiming release or connection capability. Configs from an existing
installation are not copied or overwritten by the build.

The desktop build entrypoint is v2rayN/ArasClient.Secure.slnx. CLI builds
and tests should run against disposable fixtures with network disabled;
no GitHub Release should be created by this tree.
