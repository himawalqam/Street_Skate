#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""《禁忌力学》20 关 Prefab 结构指纹采集器（纯离线 / 只读 / 可复现）。

用途：Wave 2 资源复用与启动性能优化的「改前 / 改后」回归证据。
只解析工程的 YAML / 文本资产，不依赖 Unity、不打开编辑器、不进 PlayMode、
不构建、不修改任何 Assets 内容；输出仅写入 Docs/audit/。

用法（在工程根目录执行）：
  python Docs/audit/perf_stage_fingerprint.py --label before
  python Docs/audit/perf_stage_fingerprint.py --label after
  python Docs/audit/perf_stage_fingerprint.py --compare before after

产出：
  Docs/audit/perf-<label>-baseline.json       结构化基线（含每层 sha256 / 总指纹）
  Docs/audit/perf-<label>-baseline.md         人读表格
  Docs/audit/perf-<label>-layers.json.gz      分层规范化文本快照（供 diff 精确定位）
  Docs/audit/diff-<A>-vs-<B>.md               改前 / 改后差异报告

8 层指纹：
  L1 结构       GameObject / 组件 class 直方图、名称、active / layer / enabled
  L2 Transform  !u!4 / !u!224 层级、本地坐标 / 旋转 / 缩放、锚点、sizeDelta
  L3 Tilemap    !u!1839735485 / 483693784 / 156049354，m_Tiles / m_TileAssetArray
  L4 Collider   !u!50/58/60/61/66/68/70/251，m_Points / m_Paths / m_Size / m_Offset ...
  L5 机关       !u!114 的 m_Script.guid -> 脚本名 + 对象路径 + 全部序列化字段
  L6 路线       Track Geometry/*.asset 的 !u!43 Mesh 几何数据 + 关卡关键点
  L7 美术       SpriteRenderer 的 Sprite/Material/颜色/尺寸/翻转/渲染层 + 资源 .meta 导入设置
  L8 引用完整性 全部 guid 引用、m_SourcePrefab、stagePrefab 映射、未解析 guid 集合

归一化（版本化，改规则必须重采 before）：
  n1 —— 浮点量化 1e-4；{fileID:N} -> @对象路径（含 guid 的引用保留为 guid:fileID）；
        按 (对象路径, class, 出现序号) 字典序；显式排除白名单 ew1。
"""
from __future__ import annotations

import argparse
import difflib
import gzip
import hashlib
import io
import json
import os
import re
import sys
from collections import Counter, defaultdict
from datetime import datetime
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
ASSETS = ROOT / "Assets"
OUT = HERE

COLLECTOR = "perf_stage_fingerprint.py v1.0.1"
NORMALIZATION = "n2"   # n1 遗漏 `stripped` 文档块与引用字段，已废弃
EXCLUDE_VERSION = "ew2"
LAYERS = ["L1", "L2", "L3", "L4", "L5", "L6", "L7", "L8"]

STAGES_DIR = ASSETS / "StreetSkate/Campaign/Stages"
GEOM_DIR = ASSETS / "StreetSkate/Campaign/Track Geometry"
SHARED_DIRS = [ASSETS / "StreetSkate/Campaign/Shared", ASSETS / "StreetSkate/Campaign/Hazards"]
DEFS_DIR = ASSETS / "StreetSkate/Resources/Campaign Stages"
HOME = ASSETS / "Scenes/ForbiddenMechanicsHome.unity"
CAMPAIGN = ASSETS / "StreetSkate/Campaign/Rooftop Campaign.asset"

# ---------------- 归一化规则（ew1 / n1） ----------------
# 这些字段是序列化噪声或编辑期元数据，不参与 L1-L7 指纹；L8 仍从原文单独扫 guid。
EXCLUDE_LINE = re.compile(
    r"^\s*(serializedVersion|m_ObjectHideFlags|m_EditorHideFlags|m_EditorClassIdentifier|"
    r"m_PrefabAsset|m_MeshMetrics\[\d+\]):"
)
FLOAT_RE = re.compile(r"(?<![\w.])(-?\d+\.\d+(?:[eE][+-]?\d+)?)")
PURE_FILEID_RE = re.compile(r"\{fileID:\s*(-?\d+)\}")
GUID_RE = re.compile(r"guid:\s*([0-9a-fA-F]{32})")
DOC_SPLIT = re.compile(r"(?m)^(?=--- !u!\d+ &-?\d+)")
# Unity prefab 中存在 `--- !u!114 &<fid> stripped` 形式的剥离块（PrefabInstance 引用），
# 必须一并纳入指纹，否则会漏掉公共 Prefab 引用证据。
DOC_HEAD = re.compile(r"^--- !u!(\d+) &(-?\d+)([ \t]+stripped)?\s*$", re.M)
NAME_RE = re.compile(r"(?m)^\s*m_Name:\s*(.*?)\s*$")
GO_RE = re.compile(r"(?m)^\s*m_GameObject:\s*\{fileID:\s*(-?\d+)\}")
FATHER_RE = re.compile(r"(?m)^\s*m_Father:\s*\{fileID:\s*(-?\d+)\}")
SCRIPT_RE = re.compile(r"m_Script:\s*\{fileID:\s*11500000,\s*guid:\s*([0-9a-fA-F]{32})")
SOURCE_PREFAB_RE = re.compile(r"m_SourcePrefab:\s*\{fileID:\s*(-?\d+),\s*guid:\s*([0-9a-fA-F]{32})")
STAGE_PREFAB_RE = re.compile(r"stagePrefab:\s*\{fileID:\s*(-?\d+),\s*guid:\s*([0-9a-fA-F]{32})")

L2_CLASSES = {4, 224}
L3_CLASSES = {1839735485, 483693784, 156049354}
L4_CLASSES = {50, 58, 60, 61, 66, 68, 70, 251}
L5_CLASSES = {114}
L7_CLASSES = {212}
ASSET_META_EXT = {".png", ".jpg", ".jpeg", ".tga", ".psd", ".ttf", ".otf", ".mp3", ".wav", ".ogg", ".mat"}
KEY_POINT_WORDS = ("Start", "Finish", "Checkpoint", "Rideable deck", "Spawn")


# ---------------- 基础工具 ----------------
def read(path: Path) -> str:
    return io.open(str(path), encoding="utf-8", errors="replace").read()


def sha(text: str) -> str:
    return hashlib.sha256(text.encode("utf-8", errors="replace")).hexdigest()


def file_sha(path: Path) -> str:
    h = hashlib.sha256()
    with io.open(str(path), "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def fmt_float(raw: str) -> str:
    try:
        v = round(float(raw), 4)
        if v == 0:
            v = 0.0
        return format(v, ".4f")
    except ValueError:
        return raw


def iso_now() -> str:
    return datetime.now().astimezone().isoformat(timespec="seconds")


def git_head() -> str:
    """纯文件读取 .git/HEAD，不调用 git 命令（只读，不产生任何仓库操作）。"""
    try:
        head = (ROOT / ".git" / "HEAD").read_text(encoding="utf-8").strip()
        if head.startswith("ref:"):
            ref = head.split(" ", 1)[1].strip()
            p = ROOT / ".git" / ref
            if p.exists():
                return p.read_text(encoding="utf-8").strip()
            packed = ROOT / ".git" / "packed-refs"
            if packed.exists():
                for line in packed.read_text(encoding="utf-8", errors="replace").splitlines():
                    if line.endswith(" " + ref):
                        return line.split(" ", 1)[0]
        return head
    except OSError:
        return "unknown"


# ---------------- 文档块与索引 ----------------
class Block:
    __slots__ = ("cls", "fid", "body", "go", "path", "identity", "norm", "stripped")

    def __init__(self, cls, fid, body, go):
        self.cls = cls
        self.fid = fid
        self.body = body
        self.go = go
        self.path = ""
        self.identity = ""
        self.norm = ""
        self.stripped = False


def docs(text: str):
    out = []
    for part in DOC_SPLIT.split(text):
        m = DOC_HEAD.match(part)
        if not m:
            continue
        cls, fid = int(m.group(1)), int(m.group(2))
        g = GO_RE.search(part)
        b = Block(cls, fid, part, int(g.group(1)) if g else 0)
        b.stripped = bool(m.group(3))
        out.append(b)
    return out


def build_index(blocks, script_names):
    go_name, tr_of_go, parent_of_tr, go_of_doc = {}, {}, {}, {}
    for b in blocks:
        if b.go:
            go_of_doc[b.fid] = b.go
        if b.cls == 1:
            m = NAME_RE.search(b.body)
            go_name[b.fid] = m.group(1) if m else ""
        if b.cls in L2_CLASSES:
            if b.go:
                tr_of_go[b.go] = b.fid
            f = FATHER_RE.search(b.body)
            parent_of_tr[b.fid] = int(f.group(1)) if f else 0

    def go_path(gofid):
        tr = tr_of_go.get(gofid)
        chain, cur, guard = [], tr, 0
        while cur and guard < 64:
            g = go_of_doc.get(cur)
            if not g:
                break
            chain.append(go_name.get(g, "?"))
            cur = parent_of_tr.get(cur, 0)
            guard += 1
        return "/".join(reversed(chain)) if chain else go_name.get(gofid, "?")

    def ref_replace(match):
        fid = int(match.group(1))
        if fid == 0:
            return "{fileID: 0}"
        g = go_of_doc.get(fid)
        if g:
            return "@GO:" + go_path(g)
        return "{fileID: %d}" % fid

    seen = Counter()
    for b in blocks:
        if b.go:
            base = go_path(b.go)
        else:
            m = SOURCE_PREFAB_RE.search(b.body)
            base = "prefabInstance:" + (m.group(2) if m else "?") if m else "(rootless)"
        b.path = base
        seen[(base, b.cls)] += 1
        b.identity = "%s|class=%d|#%d" % (base, b.cls, seen[(base, b.cls)])

        lines = []
        for line in b.body.splitlines():
            if EXCLUDE_LINE.match(line):
                continue
            if DOC_HEAD.match(line):
                lines.append("#DOC class=%d stripped=%d" % (b.cls, 1 if b.stripped else 0))
                continue
            line = PURE_FILEID_RE.sub(ref_replace, line)
            line = FLOAT_RE.sub(lambda mm: fmt_float(mm.group(1)), line)
            lines.append(line.rstrip())
        # 附加「机关脚本名」标签，使 L5 对脚本重命名敏感
        sm = SCRIPT_RE.search(b.body)
        if sm:
            lines.append("#script: " + script_names.get(sm.group(1), sm.group(1)))
        b.norm = "\n".join(lines)
    return {
        "go_name": go_name,
        "go_path": go_path,
        "go_of_doc": go_of_doc,
    }


def parse_file(path: Path, script_names):
    blocks = docs(read(path))
    idx = build_index(blocks, script_names)
    return blocks, idx


# ---------------- 8 层文本 ----------------
def layer_L1(blocks):
    rows = []
    for b in blocks:
        name = re.search(r"(?m)^\s*m_Name:\s*(.*?)\s*$", b.body)
        active = re.search(r"(?m)^\s*m_IsActive:\s*(\d+)", b.body)
        layer = re.search(r"(?m)^\s*m_Layer:\s*(\d+)", b.body)
        enabled = re.search(r"(?m)^\s*m_Enabled:\s*(\d+)", b.body)
        rows.append("|".join([
            b.identity,
            "class=%d" % b.cls,
            "stripped=%d" % (1 if b.stripped else 0),
            "name=" + (name.group(1) if name else ""),
            "active=" + (active.group(1) if active else ""),
            "layer=" + (layer.group(1) if layer else ""),
            "enabled=" + (enabled.group(1) if enabled else ""),
        ]))
    return "\n".join(sorted(rows))


def layer_for_classes(blocks, classes):
    sel = [b for b in blocks if b.cls in classes]
    return "\n".join(sorted("# " + b.identity + "\n" + b.norm for b in sel))


def layer_L6(geom_text: str, geom_bytes_sha: str, blocks):
    """路线几何：本工程 MeshCompression 开启，m_VertexData._typelessdata 与
    m_IndexBuffer 为空，实际几何数据位于 m_CompressedMesh.m_Vertices/m_Triangles.m_Data。
    这里对「原始声明 + 压缩几何 hex + 文件字节 sha256」做组合指纹，不臆造字段名。"""
    pieces = ["#mesh_file_sha256=" + geom_bytes_sha]
    for key in ("m_SubMeshes", "m_IndexBuffer", "m_VertexData", "m_CompressedMesh",
                "m_LocalAABB", "m_MeshCompression", "m_IndexFormat", "m_IsReadable",
                "m_KeepVertices", "m_KeepIndices", "m_StreamData"):
        m = re.search(r"(?m)^  " + re.escape(key) + r":", geom_text)
        if not m:
            pieces.append("#missing:" + key)
            continue
        start = m.start()
        nxt = re.search(r"(?m)^  [A-Za-z_][A-Za-z0-9_\[\]]*:", geom_text[start + 3:])
        end = start + 3 + nxt.start() if nxt else len(geom_text)
        seg = geom_text[start:end]
        seg = FLOAT_RE.sub(lambda mm: fmt_float(mm.group(1)), seg)
        pieces.append("#SEG " + key + "\n" + seg.rstrip())
    # 关卡关键点（Start / Finish / Checkpoint / Rideable deck）路径 + 本地坐标
    kp = []
    for b in blocks:
        if b.cls != 1:
            continue
        m = NAME_RE.search(b.body)
        nm = m.group(1) if m else ""
        if any(w.lower() in nm.lower() for w in KEY_POINT_WORDS):
            tr = next((t for t in blocks if t.cls in L2_CLASSES and t.go == b.fid), None)
            pos = ""
            if tr:
                pm = re.search(r"(?m)^\s*m_LocalPosition:\s*(\{[^}]*\})", tr.body)
                pos = FLOAT_RE.sub(lambda mm: fmt_float(mm.group(1)), pm.group(1)) if pm else ""
            kp.append("%s|%s|%s" % (b.identity, nm, pos))
    pieces.append("#KEYPOINTS\n" + "\n".join(sorted(kp)))
    return "\n".join(pieces)


def layer_L8(path: Path, text: str, all_meta_guids: set):
    refs = Counter(GUID_RE.findall(text))
    src = sorted(set(SOURCE_PREFAB_RE.findall(text)))
    unresolved = sorted(g for g in refs if g not in all_meta_guids and not g.startswith("0000000000000000"))
    rows = ["#file=" + str(path.relative_to(ASSETS)).replace("\\", "/")]
    rows += ["guid:%s x%d" % (g, n) for g, n in sorted(refs.items())]
    rows += ["sourcePrefab:%s:%s" % (fid, g) for fid, g in src]
    rows += ["unresolved:%s" % g for g in unresolved]
    return "\n".join(rows)


def meta_import_settings():
    """L7 附加段：所有美术 / 字体 / 音频资源的 .meta 导入设置（排除白名单）。"""
    rows = []
    for p in sorted(ASSETS.rglob("*.meta")):
        if p.suffix.lower() not in ASSET_META_EXT:
            # .meta 的 suffix 是 .meta；看去掉 .meta 后的真实扩展
            stem = p.name[:-5]
            if Path(stem).suffix.lower() not in ASSET_META_EXT:
                continue
        text = read(p)
        kept = []
        for line in text.splitlines():
            if EXCLUDE_LINE.match(line):
                continue
            line = FLOAT_RE.sub(lambda mm: fmt_float(mm.group(1)), line)
            kept.append(line.rstrip())
        rows.append("#META " + str(p.relative_to(ASSETS)).replace("\\", "/") + "\n" + "\n".join(kept))
    return "\n".join(rows)


def build_layers(path: Path, blocks, idx, geom_text, geom_file_sha, all_meta_guids, meta_settings):
    text = read(path)
    return {
        "L1": layer_L1(blocks),
        "L2": layer_for_classes(blocks, L2_CLASSES),
        "L3": layer_for_classes(blocks, L3_CLASSES),
        "L4": layer_for_classes(blocks, L4_CLASSES),
        "L5": layer_for_classes(blocks, L5_CLASSES),
        "L6": layer_L6(geom_text, geom_file_sha, blocks),
        "L7": layer_for_classes(blocks, L7_CLASSES) + "\n#ASSET_META_IMPORT_SETTINGS\n" + meta_settings,
        "L8": layer_L8(path, text, all_meta_guids),
    }


# ---------------- 计数 / 摘要 ----------------
def counts_of(path: Path, text: str, blocks):
    cls = Counter(b.cls for b in blocks)
    scripts = Counter()
    for b in blocks:
        if b.cls == 114:
            m = SCRIPT_RE.search(b.body)
            if m:
                scripts[m.group(1)] += 1
    return {
        "bytes": os.path.getsize(str(path)),
        "lines": text.count("\n") + 1,
        "gameObjects": cls.get(1, 0),
        "transforms": cls.get(4, 0) + cls.get(224, 0),
        "monoBehaviours": cls.get(114, 0),
        "spriteRenderers": cls.get(212, 0),
        "tilemaps": cls.get(1839735485, 0),
        "colliders2D": sum(cls.get(c, 0) for c in L4_CLASSES),
        "uniqueGuidRefs": len(set(GUID_RE.findall(text))),
        "sourcePrefabRefs": len(SOURCE_PREFAB_RE.findall(text)),
        "mechanismScripts": scripts,
    }


def script_name_map():
    out = {}
    for p in ASSETS.rglob("*.cs.meta"):
        m = re.search(r"(?m)^guid:\s*([0-9a-fA-F]{32})", read(p))
        if m:
            out[m.group(1)] = p.name[:-5]
    return out


def all_meta_guids():
    out = set()
    for p in ASSETS.rglob("*.meta"):
        m = re.search(r"(?m)^guid:\s*([0-9a-fA-F]{32})", read(p))
        if m:
            out.add(m.group(1))
    return out


# ---------------- 采集 ----------------
def collect(label: str):
    script_names = script_name_map()
    metaguids = all_meta_guids()
    meta_settings = meta_import_settings()
    stage_files = sorted(STAGES_DIR.glob("*.prefab"))
    shared_files = sorted(p for d in SHARED_DIRS for p in d.glob("*.prefab"))
    def_files = sorted(DEFS_DIR.glob("*.asset"))

    snapshot = {}
    global_layer = {L: [] for L in LAYERS}

    def fingerprint(path: Path, geom_text: str = "", geom_file_sha: str = ""):
        text = read(path)
        blocks, idx = parse_file(path, script_names)
        lt = build_layers(path, blocks, idx, geom_text, geom_file_sha, metaguids, meta_settings)
        lh = {L: sha(lt[L]) for L in LAYERS}
        return {
            "layerHashes": lh,
            "fingerprint": sha("".join(lh[L] for L in LAYERS)),
            "counts": counts_of(path, text, blocks),
            "_layers": lt,
        }

    levels = []
    for p in stage_files:
        g = GEOM_DIR / (p.stem + ".asset")
        gt = read(g) if g.exists() else ""
        gsha = file_sha(g) if g.exists() else "MISSING"
        r = fingerprint(p, gt, gsha)
        snapshot["stage/" + p.stem] = r.pop("_layers")
        for L in LAYERS:
            global_layer[L].append(r["layerHashes"][L])
        mechs = [(script_names.get(k, k[:8]), v) for k, v in r["counts"]["mechanismScripts"].most_common(4)]
        r["mainMechanisms"] = mechs
        r["stage"] = p.stem
        r["geometryFile"] = str(g.relative_to(ASSETS)).replace("\\", "/") if g.exists() else None
        r["geometryFileSha256"] = gsha
        levels.append(r)
        print("  [stage] %-22s GO=%-5d MB=%-4d SR=%-5d fp=%s" %
              (p.stem, r["counts"]["gameObjects"], r["counts"]["monoBehaviours"],
               r["counts"]["spriteRenderers"], r["fingerprint"][:12]))

    shared = []
    for p in shared_files:
        r = fingerprint(p)
        snapshot["shared/" + p.stem] = r.pop("_layers")
        r["name"] = str(p.relative_to(ASSETS)).replace("\\", "/")
        shared.append(r)

    home_r = fingerprint(HOME)
    snapshot["scene/ForbiddenMechanicsHome"] = home_r.pop("_layers")
    home_r["name"] = "Assets/Scenes/ForbiddenMechanicsHome.unity"

    definitions = []
    for p in def_files:
        t = read(p)
        sid = re.search(r"(?m)^\s*stageId:\s*(.*?)\s*$", t)
        sp = STAGE_PREFAB_RE.search(t)
        definitions.append({
            "file": str(p.relative_to(ASSETS)).replace("\\", "/"),
            "stageId": sid.group(1) if sid else None,
            "stagePrefabGuid": sp.group(2) if sp else None,
            "stagePrefabFileId": sp.group(1) if sp else None,
        })

    campaign_text = read(CAMPAIGN)
    two = [int(x) for x in re.findall(r"(?m)^[ ]*twoStars:[ ]*([0-9]+)", campaign_text)]
    three = [int(x) for x in re.findall(r"(?m)^[ ]*threeStars:[ ]*([0-9]+)", campaign_text)]
    campaign = {
        "file": str(CAMPAIGN.relative_to(ASSETS)).replace("\\", "/"),
        "sha256": file_sha(CAMPAIGN),
        "levelCount": len(two),
        "twoStars": two,
        "threeStars": three,
        "unlockAllLevels": bool(re.search(r"(?m)^\s*unlockAllLevels:\s*1", campaign_text)),
    }

    # GUID 完整性（全局口径，与 L8 分层口径互补）
    targets = stage_files + shared_files + [HOME]
    total_refs, unresolved = 0, Counter()
    for p in targets:
        for g in GUID_RE.findall(read(p)):
            total_refs += 1
            if g.startswith("0000000000000000"):
                continue
            if g not in metaguids:
                unresolved[g] += 1

    global_hashes = {L: sha("".join(global_layer[L])) for L in LAYERS}
    overall = sha("".join(global_hashes[L] for L in LAYERS))

    data = {
        "meta": {
            "collector": COLLECTOR,
            "normalizationVersion": NORMALIZATION,
            "excludeWhitelistVersion": EXCLUDE_VERSION,
            "generatedAt": iso_now(),
            "gitHead": git_head(),
            "method": "离线只读解析 .prefab/.unity/.asset/.meta/.cs.meta 文本；不打开 Unity、不修改 Assets",
            "layerOrder": LAYERS,
            "note_L6": "本工程 MeshCompression 开启：m_VertexData._typelessdata 与 m_IndexBuffer 为空，几何数据位于 m_CompressedMesh.m_Vertices/m_Triangles.m_Data；L6 对原始声明 + 压缩几何 hex + 文件字节 sha256 做组合指纹",
            "note_L5": "L5 使用『层级路径 + 本地坐标』而非世界坐标（离线不做矩阵变换，避免臆造）",
            "note_stripped": "计入 `--- !u!<cls> &<fid> stripped` 剥离块（PrefabInstance 引用）；因此 Transform/MonoBehaviour 计数可能略高于不含 stripped 的手工统计，以本采集器为准。n1/ew1 因遗漏此类块已废弃。",
            "stageCount": len(levels),
            "sharedPrefabCount": len(shared),
            "definitionCount": len(definitions),
        },
        "totals": {
            "globalLayerHashes": global_hashes,
            "overallFingerprint": overall,
        },
        "levels": [{k: v for k, v in r.items() if not k.startswith("_")} for r in levels],
        "shared": shared,
        "home": home_r,
        "definitions": definitions,
        "campaign": campaign,
        "guidIntegrity": {
            "metaGuidCount": len(metaguids),
            "filesScanned": len(targets),
            "guidRefsTotal": total_refs,
            "unresolvedCount": len(unresolved),
            "unresolvedOccurrences": sum(unresolved.values()),
            "unresolved": [[g, n] for g, n in unresolved.most_common()],
            "rule": "after 的未解析 guid 集合必须是 before 的子集；离线不判定真断链（需 Editor 侧白名单）",
        },
    }

    jp = OUT / ("perf-%s-baseline.json" % label)
    mp = OUT / ("perf-%s-baseline.md" % label)
    gp = OUT / ("perf-%s-layers.json.gz" % label)
    io.open(str(jp), "w", encoding="utf-8").write(json.dumps(data, ensure_ascii=False, indent=2, sort_keys=True))
    io.open(str(mp), "w", encoding="utf-8").write(markdown(data, label))
    with gzip.open(str(gp), "wt", encoding="utf-8", compresslevel=6) as f:
        json.dump(snapshot, f, ensure_ascii=False, sort_keys=True)
    print("\n产出: %s / %s / %s" % (jp.name, mp.name, gp.name))
    print("总指纹: %s" % overall)
    print("逐层哈希: " + "  ".join("%s=%s" % (L, global_hashes[L][:10]) for L in LAYERS))
    return data


# ---------------- 人读报告 ----------------
def markdown(d: dict, label: str) -> str:
    m, t = d["meta"], d["totals"]
    L = [
        "# 《禁忌力学》20 关 Prefab 指纹基线（%s）" % label,
        "",
        "- 采集器：`%s`｜归一化 `%s`｜排除白名单 `%s`" % (m["collector"], m["normalizationVersion"], m["excludeWhitelistVersion"]),
        "- 采集时间：%s｜Git HEAD：`%s`" % (m["generatedAt"], m["gitHead"]),
        "- 方法：%s" % m["method"],
        "- 关卡数：%d｜公共 Prefab：%d｜关卡 Definition：%d" % (m["stageCount"], m["sharedPrefabCount"], m["definitionCount"]),
        "- 所有数值均为 **离线实测**（文本解析），非运行时测量；优化收益一律标注「估算，未构建实测」",
        "",
        "## 总指纹",
        "",
        "```",
        "overallFingerprint = %s" % t["overallFingerprint"],
        "```",
        "",
        "| 层 | 全局 sha256 |",
        "| --- | --- |",
    ]
    for k in LAYERS:
        L.append("| %s | `%s` |" % (k, t["globalLayerHashes"][k]))
    L += [
        "",
        "> 总指纹 = sha256(8 个全局层哈希按层序拼接)；每关另有独立层哈希与关级指纹（见 json）。",
        "",
        "## 逐关数值表（离线实测）",
        "",
        "| 关 | 字节 | GO | Transform | MonoBehaviour | SpriteRenderer | Tilemap | Collider2D | 唯一guid | SrcPrefab | 主要机关 | 关级指纹(前12) |",
        "| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- | --- |",
    ]
    for r in d["levels"]:
        c = r["counts"]
        mech = ", ".join("%s x%d" % (n, v) for n, v in r["mainMechanisms"])
        L.append("| %s | %d | %d | %d | %d | %d | %d | %d | %d | %d | %s | `%s` |" % (
            r["stage"], c["bytes"], c["gameObjects"], c["transforms"], c["monoBehaviours"],
            c["spriteRenderers"], c["tilemaps"], c["colliders2D"], c["uniqueGuidRefs"],
            c["sourcePrefabRefs"], mech, r["fingerprint"][:12]))
    L += [
        "",
        "## 公共 Prefab / 首页场景（离线实测）",
        "",
        "| 对象 | 字节 | GO | MB | SR | 唯一guid | 指纹(前12) |",
        "| --- | ---: | ---: | ---: | ---: | ---: | --- |",
    ]
    for r in d["shared"] + [d["home"]]:
        c = r["counts"]
        L.append("| %s | %d | %d | %d | %d | %d | `%s` |" % (
            r["name"], c["bytes"], c["gameObjects"], c["monoBehaviours"],
            c["spriteRenderers"], c["uniqueGuidRefs"], r["fingerprint"][:12]))
    gi = d["guidIntegrity"]
    L += [
        "",
        "## 引用完整性（离线实测）",
        "",
        "| 指标 | 值 |",
        "| --- | ---: |",
        "| `.meta` guid 全集 | %d |" % gi["metaGuidCount"],
        "| 扫描文件数 | %d |" % gi["filesScanned"],
        "| guid 引用总处数 | %d |" % gi["guidRefsTotal"],
        "| 未解析 guid 个数 | %d |" % gi["unresolvedCount"],
        "| 未解析引用处数 | %d |" % gi["unresolvedOccurrences"],
        "",
        "> %s" % gi["rule"],
        "",
        "| 未解析 guid | 出现次数 |",
        "| --- | ---: |",
    ]
    for g, n in gi["unresolved"][:25]:
        L.append("| `%s` | %d |" % (g, n))
    cp = d["campaign"]
    L += [
        "",
        "## 关卡定义主表（离线实测）",
        "",
        "- 文件：`%s`｜sha256 `%s`｜关卡数 %d｜`unlockAllLevels: %s`" % (
            cp["file"], cp["sha256"], cp["levelCount"], cp["unlockAllLevels"]),
        "- twoStars 前 4：%s｜threeStars 前 4：%s" % (cp["twoStars"][:4], cp["threeStars"][:4]),
        "",
        "## 关卡 → Prefab 映射（离线实测）",
        "",
        "| stageId | stagePrefabGuid | 文件 |",
        "| --- | --- | --- |",
    ]
    for x in d["definitions"]:
        L.append("| %s | `%s` | %s |" % (x["stageId"], x["stagePrefabGuid"], x["file"]))
    L += [
        "",
        "## 使用方式",
        "",
        "```bash",
        "# 改动后重采（同一采集器 / 同一归一化规则）",
        "python Docs/audit/perf_stage_fingerprint.py --label after",
        "# 生成差异报告",
        "python Docs/audit/perf_stage_fingerprint.py --compare before after",
        "```",
        "",
        "任何差异都必须对应一张已批准的变更单；无变更单差异一律判 REGRESSION。",
        "",
        "## 已知口径说明",
        "",
        "- %s" % m["note_L6"],
        "- %s" % m["note_L5"],
        "- 浮点统一量化 1e-4（比颜色 1/255 更严格）；含 guid 的引用保留 `guid:fileID`；纯 `{fileID:N}` 归一化为 `@GO:对象路径`。",
        "- %s" % m["note_stripped"],
        "",
    ]
    return "\n".join(L)


# ---------------- 对比 ----------------
def compare(a_label: str, b_label: str):
    ja = json.loads(read(OUT / ("perf-%s-baseline.json" % a_label)))
    jb = json.loads(read(OUT / ("perf-%s-baseline.json" % b_label)))
    with gzip.open(str(OUT / ("perf-%s-layers.json.gz" % a_label)), "rt", encoding="utf-8") as f:
        la = json.load(f)
    with gzip.open(str(OUT / ("perf-%s-layers.json.gz" % b_label)), "rt", encoding="utf-8") as f:
        lb = json.load(f)

    rows, regressions, changed = [], 0, 0
    ma, mb = ja["meta"], jb["meta"]
    version_ok = (ma["collector"] == mb["collector"] and
                  ma["normalizationVersion"] == mb["normalizationVersion"] and
                  ma["excludeWhitelistVersion"] == mb["excludeWhitelistVersion"])
    keys = sorted(set(la) | set(lb))
    detail = []
    for key in keys:
        ta, tb = la.get(key, {}), lb.get(key, {})
        for L in LAYERS:
            ha, hb = ta.get(L), tb.get(L)
            if ha == hb:
                continue
            changed += 1
            regressions += 1
            diff = list(difflib.unified_diff(
                (ha or "").splitlines(), (hb or "").splitlines(),
                fromfile="%s/%s" % (a_label, L), tofile="%s/%s" % (b_label, L), n=1))
            detail.append("### %s · %s\n\n```diff\n%s\n```\n" %
                          (key, L, "\n".join(diff[:60]) + ("\n... (truncated)" if len(diff) > 60 else "")))
            rows.append("| %s | %s | `%s` | `%s` | 待填 | REGRESSION |" %
                        (key, L, (ha or "MISSING")[:12], (hb or "MISSING")[:12]))

    # 结构化摘要差异
    sumrows = []
    ca = {r["stage"]: r["counts"] for r in ja["levels"]}
    cb = {r["stage"]: r["counts"] for r in jb["levels"]}
    for st in sorted(set(ca) | set(cb)):
        x, y = ca.get(st, {}), cb.get(st, {})
        for k in ("gameObjects", "transforms", "monoBehaviours", "spriteRenderers",
                  "tilemaps", "colliders2D", "uniqueGuidRefs", "sourcePrefabRefs", "bytes"):
            if x.get(k) != y.get(k):
                sumrows.append("| %s | %s | %s | %s |" % (st, k, x.get(k), y.get(k)))

    ga = set(g for g, _ in ja["guidIntegrity"]["unresolved"])
    gb = set(g for g, _ in jb["guidIntegrity"]["unresolved"])
    new_guids = sorted(gb - ga)
    guidance = "PASS（after 未解析集合为 before 子集）" if not new_guids else "MISSING（新增未解析 GUID，需 Editor 侧确认）"
    if new_guids:
        regressions += 1
    defs_a = [(x["stageId"], x["stagePrefabGuid"]) for x in ja["definitions"]]
    defs_b = [(x["stageId"], x["stagePrefabGuid"]) for x in jb["definitions"]]
    defs_ok = defs_a == defs_b
    if not defs_ok:
        regressions += 1

    verdict = "ADEQUATE（指纹完全一致）" if (changed == 0 and not new_guids and defs_ok and version_ok) else "FAIL（存在 REGRESSION / MISSING）"
    out = [
        "# 改前 / 改后指纹对比（%s vs %s）" % (a_label, b_label),
        "",
        "- 判定：**%s**" % verdict,
        "- 采集器版本一致：%s（%s / %s）" % (version_ok, ma["collector"], mb["collector"]),
        "- A 时间：%s｜B 时间：%s" % (ma["generatedAt"], mb["generatedAt"]),
        "- A 总指纹：`%s`" % ja["totals"]["overallFingerprint"],
        "- B 总指纹：`%s`" % jb["totals"]["overallFingerprint"],
        "- 差异层/关组合数：%d｜REGRESSION 项：%d" % (changed, regressions),
        "- 关卡 → Prefab 映射一致：%s" % defs_ok,
        "- %s" % guidance,
        "",
        "> 质量门为建议性（advisory）。任何差异必须补「已批准变更单号」并逐条复核；未补前不得声明「未破坏玩法」。",
        "",
        "## 逐关 / 逐层差异",
        "",
        "| 对象 | 层 | before | after | 变更单号 | 判定 |",
        "| --- | --- | --- | --- | --- | --- |",
    ]
    out += rows if rows else ["| （无） | — | — | — | — | ADEQUATE |"]
    out += ["", "## 计数差异", "", "| 关 | 字段 | before | after |", "| --- | --- | ---: | ---: |"]
    out += sumrows if sumrows else ["| （无） | — | — | — |"]
    out += ["", "## GUID 断链集合", "", "- before 未解析：%d 个｜after 未解析：%d 个｜新增：%s" %
            (len(ga), len(gb), ", ".join(new_guids) if new_guids else "无")]
    out += ["", "## 差异明细（规范化文本，前 60 行）", ""] + (detail if detail else ["（无差异）"])
    out += ["", "---", "", "由 `%s` 生成。" % COLLECTOR, ""]
    target = OUT / ("diff-%s-vs-%s.md" % (a_label, b_label))
    io.open(str(target), "w", encoding="utf-8").write("\n".join(out))
    print("对比报告:", target.name)
    print("判定:", verdict)
    return 0 if verdict.startswith("ADEQUATE") else 1


def main():
    ap = argparse.ArgumentParser(description="20 关 Prefab 8 层离线指纹采集 / 对比")
    ap.add_argument("--label", help="采集标签，如 before / after")
    ap.add_argument("--compare", nargs=2, metavar=("A", "B"), help="对比两份基线")
    args = ap.parse_args()
    if args.compare:
        return compare(args.compare[0], args.compare[1])
    if args.label:
        collect(args.label)
        return 0
    ap.print_help()
    return 0


if __name__ == "__main__":
    sys.exit(main())
