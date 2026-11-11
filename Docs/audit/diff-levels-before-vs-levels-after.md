# 关卡改前 / 改后对比

- A：2026-11-11T13:32:10+08:00　B：2026-11-11T14:16:10+08:00
- 覆盖关卡：20/20 关出现可量化变化

## 汇总对比

| 版本 | DI 均值 | DI 极差 | DI-关序相关 | 检查点总数 | 最长连续上升 | GameObject 总数 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 改前 | 52.7 | 40.3 | 0.19 | 21 | 4 | 1216 |
| 改后 | 69.7 | 22.7 | -0.215 | 377 | 1 | 5212 |

## 逐关差异

| # | 关卡 | 变化项数 | DI | 明细 |
| ---: | --- | ---: | ---: | --- |
| 01 | 01_FIRSTPUSH | 9 | 27.7 → 59.7 | span: 81.4 → 639.0; checkpoints: 1 → 12; checkpointSpacing: 40.7 → 49.2; tags: 20 → 82; flatRatio: 0.518 → 0.066; actionDensity: 3.7 → 0.5; DI: 27.7 → 59.7; gameObjects: 43 → 165; cues: 2 → 13 |
| 02 | 02_RAILSCHOOL | 9 | 50.9 → 77.4 | span: 115.57 → 743.0; checkpoints: 2 → 14; checkpointSpacing: 38.5 → 49.5; tags: 33 → 101; flatRatio: 0.388 → 0.06; actionDensity: 6.9 → 1.1; DI: 50.9 → 77.4; gameObjects: 66 → 201; cues: 3 → 15 |
| 03 | 03_ROOFTOPSTEPS | 9 | 55.4 → 74.2 | span: 116.65 → 837.0; checkpoints: 1 → 16; checkpointSpacing: 58.3 → 49.2; tags: 23 → 108; flatRatio: 0.133 → 0.019; actionDensity: 5.1 → 0.7; DI: 55.4 → 74.2; gameObjects: 60 → 228; cues: 3 → 18 |
| 04 | 04_MORNINGCIRCUIT | 9 | 55.9 → 73.9 | span: 124.2 → 752.0; checkpoints: 1 → 14; checkpointSpacing: 62.1 → 50.1; tags: 13 → 87; flatRatio: 0.15 → 0.025; actionDensity: 4.8 → 0.8; DI: 55.9 → 73.9; gameObjects: 42 → 188; cues: 3 → 16 |
| 05 | 05_LOADINGDOCKS | 9 | 64.1 → 72.2 | span: 159.35 → 855.0; checkpoints: 1 → 16; checkpointSpacing: 79.7 → 50.3; tags: 16 → 101; flatRatio: 0.038 → 0.007; actionDensity: 4.4 → 0.8; DI: 64.1 → 72.2; gameObjects: 54 → 222; cues: 3 → 18 |
| 06 | 06_CRANEYARD | 8 | 51.2 → 65.0 | span: 117.13 → 940.0; checkpoints: 1 → 18; checkpointSpacing: 58.6 → 49.5; tags: 27 → 124; actionDensity: 5.1 → 0.6; DI: 51.2 → 65.0; gameObjects: 74 → 266; cues: 3 → 20 |
| 07 | 07_SCAFFOLDLINE | 9 | 52.9 → 74.4 | span: 98.85 → 855.0; checkpoints: 1 → 16; checkpointSpacing: 49.4 → 50.3; tags: 20 → 105; flatRatio: 0.123 → 0.014; actionDensity: 6.1 → 0.7; DI: 52.9 → 74.4; gameObjects: 54 → 222; cues: 3 → 18 |
| 08 | 08_SHIFTCHANGE | 9 | 64.3 → 71.9 | span: 171.85 → 949.0; checkpoints: 1 → 18; checkpointSpacing: 85.9 → 49.9; tags: 14 → 110; flatRatio: 0.083 → 0.015; actionDensity: 1.7 → 0.3; DI: 64.3 → 71.9; gameObjects: 59 → 250; cues: 3 → 20 |
| 09 | 09_WATERFRONT | 9 | 54.0 → 71.8 | span: 123.6 → 1034.0; checkpoints: 1 → 19; checkpointSpacing: 61.8 → 51.7; tags: 10 → 112; flatRatio: 0.135 → 0.016; actionDensity: 4.0 → 0.5; DI: 54.0 → 71.8; gameObjects: 38 → 240; cues: 3 → 21 |
| 10 | 10_BREAKWATER | 9 | 62.3 → 82.1 | span: 102.77 → 959.0; checkpoints: 1 → 18; checkpointSpacing: 51.4 → 50.5; tags: 24 → 120; flatRatio: 0.092 → 0.01; actionDensity: 6.8 → 0.7; DI: 62.3 → 82.1; gameObjects: 57 → 247; cues: 3 → 20 |
| 11 | 11_CONTAINERROOFS | 9 | 42.8 → 66.9 | span: 94.5 → 1043.0; checkpoints: 1 → 19; checkpointSpacing: 47.2 → 52.1; tags: 27 → 129; flatRatio: 0.166 → 0.015; actionDensity: 7.4 → 0.7; DI: 42.8 → 66.9; gameObjects: 62 → 264; cues: 3 → 21 |
| 12 | 12_HARBORCIRCUIT | 9 | 52.9 → 64.8 | span: 138.37 → 1119.0; checkpoints: 1 → 21; checkpointSpacing: 69.2 → 50.9; tags: 26 → 140; flatRatio: 0.043 → 0.005; actionDensity: 4.3 → 0.5; DI: 52.9 → 64.8; gameObjects: 74 → 300; cues: 3 → 23 |
| 13 | 13_AMBERLINE | 9 | 34.3 → 66.4 | span: 82.45 → 1053.0; checkpoints: 1 → 20; checkpointSpacing: 41.2 → 50.1; tags: 18 → 126; flatRatio: 0.317 → 0.025; actionDensity: 6.1 → 0.5; DI: 34.3 → 66.4; gameObjects: 46 → 259; cues: 3 → 22 |
| 14 | 14_SUNSETRELAY | 9 | 46.6 → 62.0 | span: 128.47 → 1128.0; checkpoints: 1 → 21; checkpointSpacing: 64.2 → 51.3; tags: 33 → 146; flatRatio: 0.093 → 0.011; actionDensity: 2.3 → 0.3; DI: 46.6 → 62.0; gameObjects: 84 → 309; cues: 3 → 23 |
| 15 | 15_LONGSHADOWS | 9 | 68.0 → 74.8 | span: 167.2 → 1203.0; checkpoints: 1 → 22; checkpointSpacing: 83.6 → 52.3; tags: 11 → 130; flatRatio: 0.036 → 0.005; actionDensity: 2.4 → 0.3; DI: 68.0 → 74.8; gameObjects: 50 → 286; cues: 3 → 24 |
| 16 | 16_LASTLIGHT | 9 | 41.2 → 59.4 | span: 119.45 → 1137.0; checkpoints: 1 → 21; checkpointSpacing: 59.7 → 51.7; tags: 21 → 134; flatRatio: 0.126 → 0.013; actionDensity: 3.3 → 0.4; DI: 41.2 → 59.4; gameObjects: 66 → 290; cues: 3 → 23 |
| 17 | 17_NEONENTRY | 9 | 41.1 → 73.8 | span: 86.3 → 1203.0; checkpoints: 1 → 22; checkpointSpacing: 43.1 → 52.3; tags: 29 → 148; flatRatio: 0.403 → 0.029; actionDensity: 7.0 → 0.5; DI: 41.1 → 73.8; gameObjects: 61 → 297; cues: 3 → 24 |
| 18 | 18_NIGHTFREIGHT | 9 | 62.2 → 67.2 | span: 179.55 → 1278.0; checkpoints: 1 → 24; checkpointSpacing: 89.8 → 51.1; tags: 12 → 143; flatRatio: 0.045 → 0.006; actionDensity: 2.8 → 0.4; DI: 62.2 → 67.2; gameObjects: 57 → 316; cues: 3 → 26 |
| 19 | 19_SKYLINERELAY | 9 | 61.6 → 64.5 | span: 198.52 → 1213.0; checkpoints: 1 → 23; checkpointSpacing: 99.3 → 50.5; tags: 36 → 161; flatRatio: 0.075 → 0.012; actionDensity: 2.0 → 0.3; DI: 61.6 → 64.5; gameObjects: 95 → 342; cues: 3 → 25 |
| 20 | 20_MIDNIGHTRUN | 9 | 64.2 → 72.1 | span: 168.58 → 1260.0; checkpoints: 1 → 23; checkpointSpacing: 84.3 → 52.5; tags: 22 → 146; flatRatio: 0.071 → 0.01; actionDensity: 3.0 → 0.4; DI: 64.2 → 72.1; gameObjects: 74 → 320; cues: 3 → 25 |

## DI 曲线

```
改前  27.7  50.9  55.4  55.9  64.1  51.2  52.9  64.3  54.0  62.3  42.8  52.9  34.3  46.6  68.0  41.2  41.1  62.2  61.6  64.2
改后  59.7  77.4  74.2  73.9  72.2  65.0  74.4  71.9  71.8  82.1  66.9  64.8  66.4  62.0  74.8  59.4  73.8  67.2  64.5  72.1
```
