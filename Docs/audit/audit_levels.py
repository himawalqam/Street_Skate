#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Street Skate 关卡审计（离线、只读、可重复）。

用途：为「20 关系统性重设计」提供改前 / 改后可对比的量化基线。
只解析工程里的文本文件，不打开 Unity、不修改 Assets、不需要编辑器。

用法（在工程根目录执行）：
  python Docs/audit/audit_levels.py --label before
  python Docs/audit/audit_levels.py --label after
  python Docs/audit/audit_levels.py --compare Docs/audit/levels-before.json Docs/audit/levels-after.json

产出（写入 Docs/audit/）：
  levels-<label>.json   结构化基线，供脚本 diff
  levels-<label>.md     人读表格
  diff-<A>-vs-<B>.md    前后对比报告
"""
from __future__ import annotations

import argparse
import io
import json
import math
import re
from collections import Counter
from datetime import datetime, timezone
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
OUT = HERE
STAGES = ROOT / "Assets/StreetSkate/Campaign/Stages"
GEOM = ROOT / "Assets/StreetSkate/Campaign/Track Geometry"
ROUTES = ROOT / "Assets/StreetSkate/Editor/CampaignTrackCourse.Routes.cs"
COURSE = ROOT / "Assets/StreetSkate/Editor/CampaignTrackCourse.cs"
CAMPAIGN = ROOT / "Assets/StreetSkate/Campaign/Rooftop Campaign.asset"
BUILD = ROOT / "ProjectSettings/EditorBuildSettings.asset"
SPAWN_X = 2.4  # CampaignTrackBaker.cs:21

DOC_SPLIT = re.compile(r"(?m)^(?=--- !u!\d+ &-?\d+)")
DOC_HEAD = re.compile(r"--- !u!(\d+) &(-?\d+)")
NAME_RE = re.compile(r"(?m)^\s*m_Name:\s*(.*?)\s*$")
POS_RE = re.compile(r"m_LocalPosition:\s*\{x:\s*([^,]+),\s*y:\s*([^,]+),\s*z:")
GO_RE = re.compile(r"m_GameObject:\s*\{fileID:\s*(-?\d+)\}")
TAG_RE = re.compile(r"^Tag \d+$")
CP_RE = re.compile(r"^Checkpoint \d+$")
PRIMS = ["Flat", "Slope", "Roller", "Bowl", "Stairs", "Gap", "UpperDeck", "Rail",
         "SteelLoop", "BoostLoop", "GravityLoop", "WallTransfer", "Segment", "Goals"]

# 难度指数 DI（诊断用相对指数，不是游戏内数值红线）
WEIGHTS = {"action": 0.35, "chain": 0.30, "span": 0.20, "density": 0.15}
ACTION_CAP, CHAIN_CAP, SPAN_MIN, SPAN_RANGE, FLAT_CAP = 14.0, 6.0, 80.0, 120.0, 0.35


def read(path: Path) -> str:
    return io.open(str(path), encoding="utf-8", errors="replace").read()


def blocks(text: str):
    out = []
    for part in DOC_SPLIT.split(text):
        m = DOC_HEAD.match(part)
        if m:
            out.append((int(m.group(1)), int(m.group(2)), part))
    return out


def array_len(block: str, key: str) -> int:
    """统计 Unity YAML 里形如 `  key:\n  - item\n  - item` 的数组长度。"""
    lines = block.splitlines()
    for i, line in enumerate(lines):
        if re.match(r"^\s{2}" + re.escape(key) + r":\s*$", line):
            n = 0
            for nxt in lines[i + 1:]:
                # 数组条目行本身也以两个空格 + 非空白开头，必须先判条目再判下一字段
                if re.match(r"^\s{2}-\s", nxt):
                    n += 1
                    continue
                if re.match(r"^\s{2}\S", nxt):
                    break
            return n
    return 0


def first_int(block: str, key: str, default=None):
    m = re.search(r"(?m)^\s*" + re.escape(key) + r":\s*(-?\d+)", block)
    return int(m.group(1)) if m else default


def first_str(block: str, key: str, default=""):
    m = re.search(r"(?m)^\s*" + re.escape(key) + r":\s*(.*?)\s*$", block)
    return m.group(1) if m else default


def parse_scene(path: Path) -> dict:
    text = read(path)
    parts = blocks(text)
    classes = Counter(cls for cls, _, _ in parts)
    go_names, transform_x = {}, {}
    run_block, challenge_block = "", ""
    for cls, fid, body in parts:
        if cls == 1:
            m = NAME_RE.search(body)
            go_names[fid] = m.group(1) if m else ""
        elif cls == 4:
            g = GO_RE.search(body)
            p = POS_RE.search(body)
            if g and p:
                transform_x[int(g.group(1))] = float(p.group(1))
        elif cls == 114:
            if re.search(r"(?m)^\s*stageIndex:", body):
                run_block = body
            if re.search(r"(?m)^\s*twoStarSteps:", body):
                challenge_block = body

    names = list(go_names.values())
    finish_ids = [fid for fid, name in go_names.items() if name.strip() == "Finish"]
    spawn_ids = [fid for fid, name in go_names.items() if name.strip() == "Start"]
    finish_x = transform_x.get(finish_ids[0]) if finish_ids else None
    spawn_x = transform_x.get(spawn_ids[0]) if spawn_ids else None

    def ncontains(word):
        return sum(1 for n in names if word.lower() in n.lower())

    return {
        "scene": path.stem,
        "stageIndex": first_int(run_block, "stageIndex"),
        "finishX": finish_x,
        "spawnX": spawn_x,
        "span": round(finish_x - SPAWN_X, 2) if finish_x is not None else None,
        "gameObjects": classes.get(1, 0),
        "components": dict(sorted(classes.items())),
        "tags": sum(1 for n in names if TAG_RE.match(n.strip())),
        "checkpoints": sum(1 for n in names if CP_RE.match(n.strip())),
        "cues": array_len(run_block, "cues"),
        "pickups": array_len(run_block, "pickups"),
        "twoStarSteps": array_len(challenge_block, "twoStarSteps"),
        "threeStarSteps": array_len(challenge_block, "threeStarSteps"),
        "twoStarHint": first_str(challenge_block, "twoStarHint"),
        "threeStarHint": first_str(challenge_block, "threeStarHint"),
        "fallHeight": first_int(run_block, "fallHeight"),
        "features": {
            "decks": ncontains("Rideable deck"),
            "loops": ncontains("Steel loop"),
            "walls": ncontains("Wall transfer"),
            "hazardStripes": ncontains("Hazard stripe"),
            "arrows": ncontains("Track direction arrow"),
            "landingBrackets": ncontains("Landing bracket"),
            "routeSigns": ncontains("High and low route sign"),
            "gapHatching": ncontains("Gap edge hatching"),
        },
        "effectors": classes.get(251, 0),
        "edgeColliders": classes.get(68, 0),
        "spriteRenderers": classes.get(212, 0),
        "loopHulls": classes.get(58, 0),
    }


def parse_routes() -> dict:
    src = read(ROUTES)
    order = re.findall(r"(?m)^\s*(\d+)\s*=>\s*(\w+),", read(COURSE))
    method_pos = [(m.start(), m.group(1)) for m in
                  re.finditer(r"(?m)^\s*private void (\w+)\(\)\s*$", src)]
    bodies = {}
    for i, (pos, name) in enumerate(method_pos):
        end = method_pos[i + 1][0] if i + 1 < len(method_pos) else len(src)
        bodies[name] = src[pos:end]
    result = {}
    for idx, method in order:
        body = bodies.get(method, "")
        if not body:
            continue
        calls = {k: len(re.findall(r"\b" + k + r"\s*\(", body)) for k in PRIMS}
        flats = [float(v) for v in re.findall(r"\bFlat\(([\d.]+)f?\)", body)]
        gaps = [float(v) for v in re.findall(r"\bGap\(([\d.]+)f?", body)]
        active = sum(calls[k] for k in
                     ["Gap", "Bowl", "Roller", "Stairs", "Slope", "Rail",
                      "BoostLoop", "GravityLoop", "WallTransfer"])
        result[int(idx)] = {
            "method": method,
            "calls": calls,
            "activeElements": active,
            "flatTotal": round(sum(flats), 2),
            "gapCount": len(gaps),
            "gapMax": round(max(gaps), 2) if gaps else 0.0,
            "gapMean": round(sum(gaps) / len(gaps), 2) if gaps else 0.0,
        }
    return result


def parse_campaign() -> dict:
    text = read(CAMPAIGN)
    two = [int(v) for v in re.findall(r"(?m)^\s*twoStars:\s*(\d+)", text)]
    three = [int(v) for v in re.findall(r"(?m)^\s*threeStars:\s*(\d+)", text)]
    return {i: {"twoStarsScore": two[i] if i < len(two) else None,
                "threeStarsScore": three[i] if i < len(three) else None}
            for i in range(len(two))}


def parse_project_settings() -> dict:
    p2 = read(ROOT / "ProjectSettings/Physics2DSettings.asset")
    tm = read(ROOT / "ProjectSettings/TimeManager.asset")
    pv = read(ROOT / "ProjectSettings/ProjectVersion.txt")
    sk = read(ROOT / "Assets/StreetSkate/Scripts/RooftopSkater.cs")
    tr = read(ROOT / "Assets/StreetSkate/Scripts/RooftopSkater.Track.cs")

    def grab(text, pattern, cast=float):
        m = re.search(pattern, text)
        return cast(m.group(1)) if m else None

    return {
        "unityVersion": first_str(pv, "m_EditorVersion"),
        "gravityY": grab(p2, r"m_Gravity:\s*\{x:\s*[^,]+,\s*y:\s*([^}]+)\}"),
        "velocityIterations": grab(p2, r"m_VelocityIterations:\s*(\d+)", int),
        "positionIterations": grab(p2, r"m_PositionIterations:\s*(\d+)", int),
        "fixedTimestep": grab(tm, r"Fixed Timestep:\s*([\d.]+)"),
        "topSpeed": grab(sk, r"TopSpeed\s*=\s*([\d.]+)f"),
        "shortJump": grab(sk, r"shortJump\s*=\s*([\d.]+)f"),
        "peakJump": grab(sk, r"peakJump\s*=\s*([\d.]+)f"),
        "chargeDuration": grab(sk, r"chargeDuration\s*=\s*([\d.]+)f"),
        "airAlignStiffness": grab(tr, r"grounded\s*\?\s*245f\s*:\s*([\d.]+)f"),
        "airAlignLimit": grab(tr, r"grounded\s*\?\s*9800f\s*:\s*([\d.]+)f"),
        "flipActionExists": "Flip" in read(ROOT / "Assets/StreetSkate/Scripts/RooftopRouteChallenge.cs"),
        "bestTimeShownInHud": "bestTime" in read(ROOT / "Assets/StreetSkate/Scripts/RooftopHud.cs"),
    }


def difficulty_index(level: dict) -> float:
    """DI = 100 * (0.35*min(A/14,1) + 0.30*min(L/6,1)
                    + 0.20*clamp((S-80)/120,0,1) + 0.15*(1-min(T/0.35,1)))
    A=主动作要素数, L=三星步数, S=跨度(世界单位), T=平段总宽/跨度。取值 [0,100]。
    """
    a = level["activeElements"]
    l = level["threeStarSteps"]
    s = level["span"] or 0.0
    t = (level["flatTotal"] / s) if s else 0.0
    clamp01 = lambda v: max(0.0, min(1.0, v))
    return round(100 * (
        WEIGHTS["action"] * clamp01(a / ACTION_CAP)
        + WEIGHTS["chain"] * clamp01(l / CHAIN_CAP)
        + WEIGHTS["span"] * clamp01((s - SPAN_MIN) / SPAN_RANGE)
        + WEIGHTS["density"] * (1 - clamp01(t / FLAT_CAP))
    ), 1)


def pearson(xs, ys):
    n = len(xs)
    if n < 2:
        return 0.0
    mx, my = sum(xs) / n, sum(ys) / n
    num = sum((x - mx) * (y - my) for x, y in zip(xs, ys))
    dx = math.sqrt(sum((x - mx) ** 2 for x in xs))
    dy = math.sqrt(sum((y - my) ** 2 for y in ys))
    return round(num / (dx * dy), 3) if dx and dy else 0.0


def collect() -> dict:
    files = sorted(STAGES.glob("*.unity"))
    routes = parse_routes()
    campaign = parse_campaign()
    levels = []
    for path in files:
        lv = parse_scene(path)
        idx = lv["stageIndex"]
        if idx is None:
            continue
        lv.update(routes.get(idx, {"method": "", "calls": {}, "activeElements": 0,
                                   "flatTotal": 0.0, "gapCount": 0, "gapMax": 0.0,
                                   "gapMean": 0.0}))
        lv.update(campaign.get(idx, {}))
        lv["span"] = lv["span"] or 0.0
        lv["flatRatio"] = round(lv["flatTotal"] / lv["span"], 3) if lv["span"] else 0.0
        lv["checkpointSpacing"] = round(lv["span"] / (lv["checkpoints"] + 1), 1)
        lv["tagDensity"] = round(lv["tags"] / lv["span"] * 100, 1) if lv["span"] else 0.0
        lv["actionDensity"] = round(lv["activeElements"] / lv["span"] * 100, 1) if lv["span"] else 0.0
        lv["DI"] = difficulty_index(lv)
        levels.append(lv)

    dis = [lv["DI"] for lv in levels]
    total_cp = sum(lv["checkpoints"] for lv in levels)
    rises = sum(1 for a, b in zip(dis, dis[1:]) if b > a)
    max_rise_run, run = 0, 0
    for a, b in zip(dis, dis[1:]):
        run = run + 1 if b > a else 0
        max_rise_run = max(max_rise_run, run)
    return {
        "meta": {
            "generatedAt": datetime.now(timezone.utc).astimezone().isoformat(timespec="seconds"),
            "collector": "Docs/audit/audit_levels.py v1",
            "method": "离线解析 .unity / .cs / .asset 文本；不打开 Unity、不修改 Assets",
            "unityVersion": parse_project_settings()["unityVersion"],
            "sceneCount": len(levels),
            "diFormula": "DI=100*(0.35*min(A/14,1)+0.30*min(L/6,1)+0.20*clamp((S-80)/120,0,1)+0.15*(1-min(T/0.35,1)))",
            "diBounds": "全最小 A=0,L=0,S<=80,T>=0.35 -> 0；全最大 A>=14,L>=6,S>=200,T=0 -> 100",
        },
        "project": parse_project_settings(),
        "summary": {
            "DI": dis,
            "DImean": round(sum(dis) / len(dis), 1) if dis else 0,
            "DImin": min(dis) if dis else 0,
            "DImax": max(dis) if dis else 0,
            "DIrange": round(max(dis) - min(dis), 1) if dis else 0,
            "DIstd": round(math.sqrt(sum((d - sum(dis) / len(dis)) ** 2 for d in dis) / len(dis)), 1) if dis else 0,
            "DIvsStageCorrelation": pearson(list(range(len(dis))), dis),
            "risingPairs": rises,
            "longestRisingRun": max_rise_run,
            "checkpointsTotal": total_cp,
            "stagesWithOneCheckpoint": sum(1 for lv in levels if lv["checkpoints"] == 1),
            "tagsTotal": sum(lv["tags"] for lv in levels),
            "cuesTotal": sum(lv["cues"] for lv in levels),
            "gameObjectsTotal": sum(lv["gameObjects"] for lv in levels),
            "threeStarStepsTotal": sum(lv["threeStarSteps"] for lv in levels),
        },
        "levels": levels,
    }


def markdown(data: dict) -> str:
    s = data["summary"]
    p = data["project"]
    lines = [
        "# Street Skate 关卡审计基线",
        "",
        f"- 采集时间：{data['meta']['generatedAt']}",
        f"- Unity 版本：{data['meta']['unityVersion']}；采集方式：{data['meta']['method']}",
        f"- 场景数：{data['meta']['sceneCount']}（构建列表启用 20 关）",
        "",
        "## 汇总",
        "",
        "| 指标 | 改前值 | 说明 |",
        "| --- | ---: | --- |",
        f"| DI 均值 / 最小 / 最大 | {s['DImean']} / {s['DImin']} / {s['DImax']} | 诊断用相对指数，非游戏内数值 |",
        f"| DI 极差 / 标准差 | {s['DIrange']} / {s['DIstd']} | 极差小 = 难度曲线扁平 |",
        f"| DI 与关序相关系数 | {s['DIvsStageCorrelation']} | 越接近 1 越符合从易到难 |",
        f"| 最长连续上升段 | {s['longestRisingRun']} 关 | 规范上限 2 |",
        f"| 检查点总数 / 仅 1 个检查点的关 | {s['checkpointsTotal']} / {s['stagesWithOneCheckpoint']} | 重试成本 |",
        f"| 金标总数 / 提示文本总数 / 三星步总数 | {s['tagsTotal']} / {s['cuesTotal']} / {s['threeStarStepsTotal']} | 关卡要素量 |",
        f"| GameObject 总数 | {s['gameObjectsTotal']} | 场景规模 |",
        f"| 重力 / 固定步长 | {p['gravityY']} / {p['fixedTimestep']} s | Physics2D / Time |",
        f"| 速度上限 / 跳跃冲量 | {p['topSpeed']} / {p['shortJump']}~{p['peakJump']} | RooftopSkater |",
        f"| 空翻动作已定义 | {p['flipActionExists']} | RooftopRouteChallenge.Action |",
        f"| 最佳时间在 HUD 展示 | {p['bestTimeShownInHud']} | RooftopHud |",
        "",
        "## 逐关指标",
        "",
        "| # | 关卡 | 跨度 | 检查点 | 重试间距 | 金标 | 二星步 | 三星步 | 动作要素 | 平段比 | 三星分阈值 | DI |",
        "| ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |",
    ]
    for lv in data["levels"]:
        lines.append(
            f"| {lv['stageIndex'] + 1:02d} | {lv['scene']} | {lv['span']:.1f} | {lv['checkpoints']} | "
            f"{lv['checkpointSpacing']:.1f} | {lv['tags']} | {lv['twoStarSteps']} | {lv['threeStarSteps']} | "
            f"{lv['activeElements']} | {lv['flatRatio']:.2f} | {lv.get('threeStarsScore')} | {lv['DI']} |"
        )
    lines += ["", "## DI 曲线", "", "```", " ".join(f"{d:>5.1f}" for d in s["DI"]), "```", "",
              "## 难度指数公式与极值验算", "",
              f"`{data['meta']['diFormula']}`", "",
              "- A = Routes.cs 每关方法内 Gap+Bowl+Roller+Stairs+Slope+Rail+BoostLoop+GravityLoop+WallTransfer 的静态调用数（整数 ≥ 0）",
              "- L = 场景中 threeStarSteps 条数（整数 ≥ 0）；S = Finish.x − Spawn.x（世界单位）；T = 方法内 Flat 宽度总和 ÷ S",
              f"- 全最小值：{data['meta']['diBounds'].split('；')[0]}",
              f"- 全最大值：{data['meta']['diBounds'].split('；')[1]}",
              "- 所有分量先钳制到 [0,1]，权重和 = 1.00，故 DI ∈ [0,100]；未实测项一律标注「待实测」。",
              ""]
    return "\n".join(lines)


def compare(a: dict, b: dict) -> str:
    al = {lv["stageIndex"]: lv for lv in a["levels"]}
    bl = {lv["stageIndex"]: lv for lv in b["levels"]}
    keys = ["span", "checkpoints", "checkpointSpacing", "tags", "twoStarSteps", "threeStarSteps",
            "activeElements", "flatRatio", "actionDensity", "DI", "gameObjects", "cues"]
    changed = 0
    rows = []
    for idx in sorted(set(al) | set(bl)):
        x, y = al.get(idx), bl.get(idx)
        if not x or not y:
            rows.append(f"| {idx+1:02d} | 仅存在于一侧 | | | |")
            continue
        deltas = []
        for k in keys:
            va, vb = x.get(k), y.get(k)
            if isinstance(va, (int, float)) and isinstance(vb, (int, float)) and abs(vb - va) > 1e-6:
                deltas.append(f"{k}: {va} → {vb}")
        if deltas:
            changed += 1
        rows.append(f"| {idx+1:02d} | {x['scene']} | {len(deltas)} | {x['DI']} → {y['DI']} | {'; '.join(deltas) if deltas else '无变化'} |")

    def summ(d, label):
        s = d["summary"]
        return (f"| {label} | {s['DImean']} | {s['DIrange']} | {s['DIvsStageCorrelation']} | "
                f"{s['checkpointsTotal']} | {s['longestRisingRun']} | {s['gameObjectsTotal']} |")

    return "\n".join([
        "# 关卡改前 / 改后对比", "",
        f"- A：{a['meta']['generatedAt']}　B：{b['meta']['generatedAt']}",
        f"- 覆盖关卡：{changed}/{len(set(al) | set(bl))} 关出现可量化变化", "",
        "## 汇总对比", "",
        "| 版本 | DI 均值 | DI 极差 | DI-关序相关 | 检查点总数 | 最长连续上升 | GameObject 总数 |",
        "| --- | ---: | ---: | ---: | ---: | ---: | ---: |",
        summ(a, "改前"), summ(b, "改后"), "",
        "## 逐关差异", "",
        "| # | 关卡 | 变化项数 | DI | 明细 |",
        "| ---: | --- | ---: | ---: | --- |",
        *rows, "",
        "## DI 曲线", "", "```",
        "改前 " + " ".join(f"{d:>5.1f}" for d in a["summary"]["DI"]),
        "改后 " + " ".join(f"{d:>5.1f}" for d in b["summary"]["DI"]),
        "```", "",
    ])


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--label", default="before")
    ap.add_argument("--compare", nargs=2, metavar=("A.json", "B.json"))
    args = ap.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)

    if args.compare:
        a = json.loads(read(Path(args.compare[0])))
        b = json.loads(read(Path(args.compare[1])))
        pa, pb = Path(args.compare[0]).stem, Path(args.compare[1]).stem
        target = OUT / f"diff-{pa}-vs-{pb}.md"
        io.open(str(target), "w", encoding="utf-8").write(compare(a, b))
        print("对比报告:", target.relative_to(ROOT))
        return

    data = collect()
    jp = OUT / f"levels-{args.label}.json"
    mp = OUT / f"levels-{args.label}.md"
    io.open(str(jp), "w", encoding="utf-8").write(json.dumps(data, ensure_ascii=False, indent=2))
    io.open(str(mp), "w", encoding="utf-8").write(markdown(data))
    print("场景数:", data["meta"]["sceneCount"])
    print("DI:", data["summary"]["DI"])
    print("相关:", data["summary"]["DIvsStageCorrelation"], "极差:", data["summary"]["DIrange"])
    print("检查点总数:", data["summary"]["checkpointsTotal"])
    print("产出:", jp.relative_to(ROOT), mp.relative_to(ROOT))


if __name__ == "__main__":
    main()
