# 旧基线归档状态 · SUPERSEDED

- 归档时间：2026-12-03T16:01:16+08:00
- 归档方式：**等字节副本**（原文件保持原地、未改写、未删除），本目录内所有文件均可逆。
- 副本一律标记 `SUPERSEDED`，不得作为 Wave 2 的 before 基线使用。

| 文件 | 原始 sha256 | 副本一致性 |
| --- | --- | --- |
| `levels-before.json` | `6912946f4e72619cd8833050346ab6cc538beeac563261d7ade8a159123ffa9a` | identical=True |
| `levels-before.md` | `357fe06c70efc67840b35ed61b9ac6604a3d58005d3dc2f943da5757ddb278f1` | identical=True |
| `unity-check-before.json` | `11504f73aa3e16430ab291b0c5ef3c454d8504b77d2005232b0eb1ff9618d1b2` | identical=True |
| `audit_levels.py` | `617d36693d96f8b3a896ad94adca13ac1f15e25f8917a7f8d0c22911b689f388` | identical=True |

## 失效原因

1. `audit_levels.py` 的 `STAGES` 指向 `Assets/StreetSkate/Campaign/Stages/*.unity`；当前该目录 `*.unity` = 0 个、关卡实体为 20 个 `*.prefab`，采集器跑不出 20 关数据。
2. `levels-before.json` / `.md` 采集于 2026-11-11，`threeStarsScore` 与当前 `Rooftop Campaign.asset` 的 20/20 关全部漂移（旧 1440/2000/2700/2700… vs 当前 3800/10100/13800/15700…）。
3. `unity-check-before.json` 的 GUID 口径（38 个 / 1543 处）与新采集器口径（23 个 / 6454 处）不一致，需 Editor 侧统一白名单后方可复用。

## 生效基线

- 新基线：`Docs/audit/perf-before-baseline.json` / `.md` / `perf-before-layers.json.gz`
- 采集器：`Docs/audit/perf_stage_fingerprint.py v1.0.1`（归一化 n2 / 白名单 ew2）
- 详见：`Docs/audit/BASELINE-STATUS.md`
