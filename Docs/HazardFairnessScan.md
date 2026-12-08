# 《禁忌力学》机关判定静态扫描

- 扫描时间：2026-12-07 15:36:25
- 正式关卡数：15
- 估算巡航速度：14.66 m/s（TopSpeed，未修改游戏速度）
- 姿态切换估算：0.42 s ≈ 6.2 m
- 满蓄跳跃跨距上限：11.2 m
- 说明：encounterX = Wave 根物体 X + encounterOffset；动作窗口由预警时间、flightLead、持续时间与速度估算，属静态推断，不等于实际命中点。

| 关卡 | 波次 | 攻击 | 低空通道 | 断口 | 疑似冲突 |
|---|---:|---:|---:|---:|---:|
| 01_FIRSTPUSH | 0 | 0 | 0 | 11 | 0 |

### 01_FIRSTPUSH 明细
- 需起跳断口 x=110.07..114.47 宽=4.40m
- 需起跳断口 x=130.53..134.93 宽=4.40m
- 异常断口 x=180.60..200.60 宽=20.00m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 需起跳断口 x=275.40..279.80 宽=4.40m
- 异常断口 x=535.52..550.12 宽=14.60m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 需起跳断口 x=585.94..592.97 宽=7.03m
- 需起跳断口 x=600.57..607.97 宽=7.40m
- 需起跳断口 x=615.17..622.92 宽=7.75m
- 异常断口 x=630.32..687.59 宽=57.27m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 需起跳断口 x=456.27..460.67 宽=4.40m
- 需起跳断口 x=475.95..480.35 宽=4.40m
| 02_RAILSCHOOL | 6 | 6 | 1 | 5 | 0 |

### 02_RAILSCHOOL 明细
- 低空通道 Low clearance duct x=325.93..336.35 长=10.42 安全高度=1.45
- 攻击 Wave 01 · Drop#1 FallingObjectHazard x=67.60 动作=Timing 执行窗口=61.20..77.43 预警起点=35.20 预警=1.78s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 02 · Low#1 SkateboardHazard x=215.71 动作=Jump 执行窗口=209.31..225.54 预警起点=184.49 预警=1.78s 持续=0.78s lead=0.35 startsHigh=False
- 攻击 Wave 03 · Cable#1 ElectricArcHazard x=260.71 动作=Crouch 执行窗口=254.31..270.25 预警起点=234.62 预警=1.78s 持续=0.48s lead=0.00 startsHigh=True low=0.58 high=1.85 damageCore=(7.02, 0.41)
- 攻击 Wave 04 · Drop#1 FallingObjectHazard x=416.33 动作=Timing 执行窗口=409.94..426.16 预警起点=383.93 预警=1.78s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 05 · Steam#1 SteamHazard x=533.14 动作=Timing 执行窗口=526.74..542.97 预警起点=507.04 预警=1.78s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 06 · Cable#1 ElectricArcHazard x=638.03 动作=Crouch 执行窗口=631.64..647.57 预警起点=611.94 预警=1.78s 持续=0.48s lead=0.00 startsHigh=True low=0.58 high=1.85 damageCore=(7.02, 0.41)
- 需起跳断口 x=397.23..405.33 宽=8.10m
- 异常断口 x=457.14..513.09 宽=55.96m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 需起跳断口 x=623.93..629.53 宽=5.60m
- 需起跳断口 x=643.93..649.53 宽=5.60m
- 断口 x=284.93..298.43 宽=13.50m 由 RooftopLift 衔接（不按裸跳跃跨度判定）
| 03_ROOFTOPSTEPS | 6 | 6 | 1 | 9 | 0 |

### 03_ROOFTOPSTEPS 明细
- 低空通道 Low clearance duct x=564.27..574.60 长=10.33 安全高度=1.45
- 攻击 Wave 01 · Drop#1 FallingObjectHazard x=159.32 动作=Timing 执行窗口=152.92..169.15 预警起点=127.80 预警=1.72s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 02 · High#1 SkateboardHazard x=208.77 动作=Crouch 执行窗口=202.37..218.60 预警起点=178.42 预警=1.72s 持续=0.78s lead=0.35 startsHigh=True
- 攻击 Wave 03 · Cable#1 ElectricArcHazard x=262.16 动作=Crouch 执行窗口=255.76..271.69 预警起点=236.94 预警=1.72s 持续=0.48s lead=0.00 startsHigh=True low=0.58 high=1.85 damageCore=(7.02, 0.41)
- 攻击 Wave 04 · Low#1 SkateboardHazard x=310.67 动作=Jump 执行窗口=304.27..320.50 预警起点=280.32 预警=1.72s 持续=0.78s lead=0.35 startsHigh=False
- 攻击 Wave 05 · Crane#1 CraneHazard x=393.63 动作=Timing 执行窗口=387.23..403.46 预警起点=364.16 预警=1.72s 持续=0.92s lead=0.29 横扫吊载
- 攻击 Wave 06 · Steam#1 SteamHazard x=514.47 动作=Timing 执行窗口=508.07..524.30 预警起点=489.26 预警=1.72s 持续=0.76s lead=0.00 竖向蒸汽
- 断口 x=6.00..11.83 宽=5.83m 由 RooftopSpringPlate 衔接（不按裸跳跃跨度判定）
- 需起跳断口 x=26.00..31.83 宽=5.83m
- 需起跳断口 x=97.27..104.77 宽=7.50m
- 需起跳断口 x=112.37..120.27 宽=7.90m
- 需起跳断口 x=127.47..135.72 宽=8.25m
- 断口 x=273.27..287.17 宽=13.90m 由 RooftopLift 衔接（不按裸跳跃跨度判定）
- 异常断口 x=449.47..469.47 宽=20.00m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 需起跳断口 x=584.10..593.50 宽=9.40m
- 异常断口 x=609.27..635.09 宽=25.83m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
| 04_MORNINGCIRCUIT | 7 | 7 | 1 | 3 | 0 |

### 04_MORNINGCIRCUIT 明细
- 低空通道 Low clearance duct x=524.68..535.02 长=10.33 安全高度=1.45
- 攻击 Wave 01 · High#1 SkateboardHazard x=67.70 动作=Crouch 执行窗口=61.30..77.53 预警起点=37.94 预警=1.68s 持续=0.78s lead=0.35 startsHigh=True
- 攻击 Wave 02 · Drop#1 FallingObjectHazard x=127.70 动作=Timing 执行窗口=121.30..137.53 预警起点=96.77 预警=1.68s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 03 · Steam#1 SteamHazard x=219.21 动作=Timing 执行窗口=212.81..229.04 预警起点=194.58 预警=1.68s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 04 · Cable#1 ElectricArcHazard x=264.21 动作=Crouch 执行窗口=257.81..273.74 预警起点=239.58 预警=1.68s 持续=0.48s lead=0.00 startsHigh=True low=0.58 high=1.85 damageCore=(7.02, 0.41)
- 攻击 Wave 05 · Crane#1 CraneHazard x=351.13 动作=Timing 执行窗口=344.73..360.96 预警起点=322.25 预警=1.68s 持续=0.92s lead=0.29 横扫吊载
- 攻击 Wave 06 · Steam#1 SteamHazard x=446.22 动作=Timing 执行窗口=439.82..456.05 预警起点=421.59 预警=1.68s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 07 · Drop#1 FallingObjectHazard x=600.58 动作=Timing 执行窗口=594.19..610.41 预警起点=569.65 预警=1.68s 持续=0.82s lead=0.43 落地坠物
- 异常断口 x=154.21..174.21 宽=20.00m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 异常断口 x=277.00..292.27 宽=15.27m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 需起跳断口 x=544.52..553.92 宽=9.40m
| 05_LOADINGDOCKS | 5 | 5 | 1 | 4 | 0 |

### 05_LOADINGDOCKS 明细
- 低空通道 Low clearance duct x=366.93..377.10 长=10.17 安全高度=1.45
- 攻击 Wave 01 · Steam#1 SteamHazard x=114.70 动作=Timing 执行窗口=108.30..124.53 预警起点=91.98 预警=1.55s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 02 · Drop#1 FallingObjectHazard x=190.55 动作=Timing 执行窗口=184.15..200.38 预警起点=161.52 预警=1.55s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 03 · Cable#1 ElectricArcHazard x=283.04 动作=Jump 执行窗口=276.65..292.58 预警起点=260.32 预警=1.55s 持续=0.48s lead=0.00 startsHigh=False low=0.58 high=1.85 damageCore=(7.02, 0.41)
- 攻击 Wave 04 · Drop#1 FallingObjectHazard x=619.63 动作=Timing 执行窗口=613.23..629.46 预警起点=590.60 预警=1.55s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 05 · Cable#1 ElectricArcHazard x=664.63 动作=Jump 执行窗口=658.23..674.16 预警起点=641.90 预警=1.55s 持续=0.48s lead=0.00 startsHigh=False low=0.58 high=1.85 damageCore=(7.02, 0.41)
- 需起跳断口 x=293.93..301.79 宽=7.85m
- 异常断口 x=309.39..333.47 宽=24.08m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 异常断口 x=554.63..574.63 宽=20.00m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 异常断口 x=324.85..348.93 宽=24.08m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
| 06_CRANEYARD | 6 | 6 | 1 | 1 | 0 |

### 06_CRANEYARD 明细
- 低空通道 Low clearance duct x=421.00..431.17 长=10.17 安全高度=1.45
- 攻击 Wave 01 · Drop#1 FallingObjectHazard x=155.50 动作=Timing 执行窗口=149.10..165.33 预警起点=126.91 预警=1.52s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 02 · Steam#1 SteamHazard x=245.50 动作=Timing 执行窗口=239.10..255.33 预警起点=223.22 预警=1.52s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 03 · Crane#1 CraneHazard x=355.78 动作=Timing 执行窗口=349.38..365.61 预警起点=329.25 预警=1.52s 持续=0.92s lead=0.29 横扫吊载
- 攻击 Wave 04 · Drop#1 FallingObjectHazard x=545.55 动作=Timing 执行窗口=539.15..555.38 预警起点=516.96 预警=1.52s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 05 · Steam#1 SteamHazard x=655.69 动作=Timing 执行窗口=649.30..665.52 预警起点=633.41 预警=1.52s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 06 · Low#1 SkateboardHazard x=703.19 动作=Jump 执行窗口=696.80..713.02 预警起点=675.78 预警=1.52s 持续=0.78s lead=0.35 startsHigh=False
- 异常断口 x=590.69..610.69 宽=20.00m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
| 07_SCAFFOLDLINE | 4 | 4 | 1 | 7 | 0 |

### 07_SCAFFOLDLINE 明细
- 低空通道 Low clearance duct x=663.60..673.60 长=10.00 安全高度=1.45
- 攻击 Wave 01 · Drop#1 FallingObjectHazard x=191.50 动作=Timing 执行窗口=185.10..201.33 预警起点=163.79 预警=1.46s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 02 · Crane#1 CraneHazard x=303.93 动作=Timing 执行窗口=297.54..313.76 预警起点=278.28 预警=1.46s 持续=0.92s lead=0.29 横扫吊载
- 攻击 Wave 03 · Cable#1 ElectricArcHazard x=423.80 动作=Jump 执行窗口=417.40..433.34 预警起点=402.40 预警=1.46s 持续=0.48s lead=0.00 startsHigh=False low=0.58 high=1.85 damageCore=(7.02, 0.41)
- 攻击 Wave 04 · Drop#1 FallingObjectHazard x=597.31 动作=Timing 执行窗口=590.91..607.14 预警起点=569.60 预警=1.46s 持续=0.82s lead=0.43 落地坠物
- 断口 x=120.00..135.50 宽=15.50m 由 RooftopLift 衔接（不按裸跳跃跨度判定）
- 需起跳断口 x=314.60..322.45 宽=7.85m
- 需起跳断口 x=330.05..338.32 宽=8.27m
- 需起跳断口 x=345.52..354.13 宽=8.62m
- 需起跳断口 x=361.53..369.60 宽=8.07m
- 需起跳断口 x=405.40..415.30 宽=9.90m
- 异常断口 x=464.81..484.81 宽=20.00m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
| 08_SHIFTCHANGE | 8 | 8 | 1 | 6 | 0 |

### 08_SHIFTCHANGE 明细
- 低空通道 Low clearance duct x=295.00..305.00 长=10.00 安全高度=1.45
- 攻击 Wave 01 · Drop#1 FallingObjectHazard x=78.00 动作=Timing 执行窗口=71.60..87.83 预警起点=50.59 预警=1.44s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 02 · Steam#1 SteamHazard x=121.20 动作=Timing 执行窗口=114.80..131.03 预警起点=100.09 预警=1.44s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 03 · Crane#1 CraneHazard x=200.50 动作=Timing 执行窗口=194.10..210.33 预警起点=175.14 预警=1.44s 持续=0.92s lead=0.29 横扫吊载
- 攻击 Wave 04 · Steam#1 SteamHazard x=339.00 动作=Timing 执行窗口=332.60..348.83 预警起点=317.89 预警=1.44s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 05 · High#1 SkateboardHazard x=391.33 动作=Crouch 执行窗口=384.94..401.16 预警起点=365.09 预警=1.44s 持续=0.78s lead=0.35 startsHigh=True
- 攻击 Wave 06 · Drop#1 FallingObjectHazard x=456.33 动作=Timing 执行窗口=449.94..466.16 预警起点=428.92 预警=1.44s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 07 · Steam#1 SteamHazard x=524.48 动作=Timing 执行窗口=518.08..534.31 预警起点=503.37 预警=1.44s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 08 · Cable#1 ElectricArcHazard x=643.69 动作=Crouch 执行窗口=637.30..653.23 预警起点=622.58 预警=1.44s 持续=0.48s lead=0.00 startsHigh=True low=0.58 high=1.85 damageCore=(7.02, 0.41)
- 通道 x=295.00..305.00 邻近波次 Wave 04 · Steam ArmX=287.00 ⇒ #1 +52.0→x=339.00 预警@317.89
- 异常断口 x=12.00..51.53 宽=39.53m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 需起跳断口 x=27.45..35.72 宽=8.27m
- 异常断口 x=42.92..67.00 宽=24.08m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 需起跳断口 x=102.80..112.70 宽=9.90m
- 需起跳断口 x=128.00..134.82 宽=6.82m
- 异常断口 x=578.69..598.69 宽=20.00m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
| 09_WATERFRONT | 7 | 7 | 1 | 6 | 0 |

### 09_WATERFRONT 明细
- 低空通道 Low clearance duct x=766.27..776.10 长=9.83 安全高度=1.45
- 攻击 Wave 01 · High#1 SkateboardHazard x=77.12 动作=Crouch 执行窗口=70.72..86.95 预警起点=51.76 预警=1.38s 持续=0.78s lead=0.35 startsHigh=True
- 攻击 Wave 02 · Drop#1 FallingObjectHazard x=133.65 动作=Timing 执行窗口=127.26..143.48 预警起点=107.12 预警=1.38s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 03 · Crane#1 CraneHazard x=243.50 动作=Timing 执行窗口=237.10..253.33 预警起点=219.02 预警=1.38s 持续=0.92s lead=0.29 横扫吊载
- 攻击 Wave 04 · Steam#1 SteamHazard x=295.56 动作=Timing 执行窗口=289.16..305.39 预警起点=275.32 预警=1.38s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 05 · Drop#1 FallingObjectHazard x=517.21 动作=Timing 执行窗口=510.81..527.04 预警起点=490.67 预警=1.38s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 06 · Cable#1 ElectricArcHazard x=583.80 动作=Crouch 执行窗口=577.40..593.34 预警起点=563.57 预警=1.38s 持续=0.48s lead=0.00 startsHigh=True low=0.58 high=1.85 damageCore=(8.24, 0.41)
- 攻击 Wave 07 · Crane#1 CraneHazard x=644.18 动作=Timing 执行窗口=637.78..654.01 预警起点=619.70 预警=1.38s 持续=0.92s lead=0.29 横扫吊载
- 异常断口 x=457.21..471.21 宽=14.00m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 需起跳断口 x=693.27..701.12 宽=7.85m
- 需起跳断口 x=708.72..716.99 宽=8.27m
- 需起跳断口 x=724.19..732.80 宽=8.62m
- 异常断口 x=740.20..797.40 宽=57.20m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 异常断口 x=412.21..457.16 宽=44.95m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
| 10_BREAKWATER | 7 | 7 | 1 | 6 | 0 |

### 10_BREAKWATER 明细
- 低空通道 Low clearance duct x=15.00..24.83 长=9.83 安全高度=1.45
- 攻击 Wave 01 · High#1 SkateboardHazard x=98.32 动作=Crouch 执行窗口=91.92..108.15 预警起点=73.25 预警=1.36s 持续=0.78s lead=0.35 startsHigh=True
- 攻击 Wave 02 · Cable#1 ElectricArcHazard x=172.50 动作=Crouch 执行窗口=166.10..182.04 预警起点=152.56 预警=1.36s 持续=0.48s lead=0.00 startsHigh=True low=0.58 high=1.85 damageCore=(8.24, 0.41)
- 攻击 Wave 03 · Low#1 SkateboardHazard x=226.62 动作=Jump 执行窗口=220.22..236.45 预警起点=201.55 预警=1.36s 持续=0.78s lead=0.35 startsHigh=False
- 攻击 Wave 04 · Drop#1 FallingObjectHazard x=331.32 动作=Timing 执行窗口=324.92..341.15 预警起点=305.08 预警=1.36s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 05 · High#1 SkateboardHazard x=440.77 动作=Crouch 执行窗口=434.37..450.60 预警起点=415.70 预警=1.36s 持续=0.78s lead=0.35 startsHigh=True
- 攻击 Wave 06 · Steam#1 SteamHazard x=512.68 动作=Timing 执行窗口=506.28..522.51 预警起点=492.74 预警=1.36s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 07 · Drop#1 FallingObjectHazard x=743.27 动作=Timing 执行窗口=736.87..753.10 预警起点=717.03 预警=1.36s 持续=0.82s lead=0.43 落地坠物
- 异常断口 x=610.96..624.96 宽=14.00m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 需起跳断口 x=677.27..685.12 宽=7.85m
- 需起跳断口 x=692.72..700.99 宽=8.27m
- 需起跳断口 x=708.19..716.80 宽=8.62m
- 异常断口 x=60.00..87.32 宽=27.32m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 异常断口 x=565.96..610.92 宽=44.96m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
| 11_CONTAINERROOFS | 9 | 9 | 1 | 6 | 0 |

### 11_CONTAINERROOFS 明细
- 低空通道 Low clearance duct x=727.00..736.67 长=9.67 安全高度=1.45
- 攻击 Wave 01 · Crane#1 CraneHazard x=78.35 动作=Timing 执行窗口=71.95..88.18 预警起点=55.04 预警=1.30s 持续=0.92s lead=0.29 横扫吊载
- 攻击 Wave 02 · Drop#1 FallingObjectHazard x=130.10 动作=Timing 执行窗口=123.70..139.93 预警起点=104.74 预警=1.30s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 03 · Cable#1 ElectricArcHazard x=177.60 动作=Jump 执行窗口=171.20..187.14 预警起点=158.54 预警=1.30s 持续=0.48s lead=0.00 startsHigh=False low=0.58 high=1.85 damageCore=(8.24, 0.41)
- 攻击 Wave 04 · Drop#1 FallingObjectHazard x=381.28 动作=Timing 执行窗口=374.88..391.11 预警起点=355.92 预警=1.30s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 05 · Crane#1 CraneHazard x=436.28 动作=Timing 执行窗口=429.88..446.11 预警起点=412.97 预警=1.30s 持续=0.92s lead=0.29 横扫吊载
- 攻击 Wave 06 · Drop#1 FallingObjectHazard x=491.54 动作=Timing 执行窗口=485.14..501.37 预警起点=466.18 预警=1.30s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 07 · Steam#1 SteamHazard x=593.21 动作=Timing 执行窗口=586.81..603.04 预警起点=574.15 预警=1.30s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 08 · High#1 SkateboardHazard x=660.71 动作=Crouch 执行窗口=654.31..670.54 预警起点=636.52 预警=1.30s 持续=0.78s lead=0.35 startsHigh=True
- 攻击 Wave 09 · Drop#1 FallingObjectHazard x=774.77 动作=Timing 执行窗口=768.37..784.60 预警起点=749.40 预警=1.30s 持续=0.82s lead=0.43 落地坠物
- 通道 x=727.00..736.67 邻近波次 Wave 09 · Drop ArmX=722.77 ⇒ #1 +52.0→x=774.77 预警@749.40
- 异常断口 x=469.20..480.54 宽=11.34m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 需起跳断口 x=268.00..275.85 宽=7.85m
- 需起跳断口 x=283.45..291.72 宽=8.27m
- 需起跳断口 x=298.92..307.53 宽=8.62m
- 异常断口 x=528.21..548.21 宽=20.00m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 异常断口 x=789.00..806.93 宽=17.93m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
| 12_HARBORCIRCUIT | 8 | 9 | 0 | 5 | 0 |

### 12_HARBORCIRCUIT 明细
- 攻击 Wave 01 · Drop#1 FallingObjectHazard x=94.00 动作=Timing 执行窗口=87.60..103.83 预警起点=66.29 预警=1.46s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 02 · High#1 SkateboardHazard x=160.60 动作=Crouch 执行窗口=154.21..170.43 预警起点=134.07 预警=1.46s 持续=0.78s lead=0.35 startsHigh=True
- 攻击 Wave 03 · Steam#1 SteamHazard x=215.56 动作=Timing 执行窗口=209.16..225.39 预警起点=194.15 预警=1.46s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 04 · Cable#1 ElectricArcHazard x=272.77 动作=Crouch 执行窗口=266.37..282.30 预警起点=251.36 预警=1.46s 持续=0.48s lead=0.00 startsHigh=True low=0.58 high=1.85 damageCore=(8.24, 0.41)
- 攻击 Wave 05 · Steam → High#1 SteamHazard x=406.47 动作=Timing 执行窗口=400.07..416.30 预警起点=385.07 预警=1.46s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 05 · Steam → High#2 SkateboardHazard x=443.97 动作=Crouch 执行窗口=437.57..453.80 预警起点=417.44 预警=1.46s 持续=0.78s lead=0.35 startsHigh=True
- 攻击 Wave 06 · Drop#1 FallingObjectHazard x=512.27 动作=Timing 执行窗口=505.87..522.10 预警起点=484.56 预警=1.46s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 07 · High#1 SkateboardHazard x=553.57 动作=Crouch 执行窗口=547.17..563.40 预警起点=527.03 预警=1.46s 持续=0.78s lead=0.35 startsHigh=True
- 攻击 Wave 08 · Steam#1 SteamHazard x=601.89 动作=Timing 执行窗口=595.49..611.72 预警起点=580.48 预警=1.46s 持续=0.76s lead=0.00 竖向蒸汽
- 需起跳断口 x=689.27..696.58 宽=7.32m
- 需起跳断口 x=709.27..716.58 宽=7.32m
- 异常断口 x=237.00..254.27 宽=17.27m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 异常断口 x=301.47..321.47 宽=20.00m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 断口 x=521.27..537.57 宽=16.30m 由 RooftopLift 衔接（不按裸跳跃跨度判定）
| 13_AMBERLINE | 9 | 9 | 1 | 3 | 0 |

### 13_AMBERLINE 明细
- 低空通道 Low clearance duct x=825.63..835.38 长=9.75 安全高度=1.45
- 攻击 Wave 01 · Low#1 SkateboardHazard x=109.50 动作=Jump 执行窗口=103.10..119.33 预警起点=84.72 预警=1.34s 持续=0.78s lead=0.35 startsHigh=False
- 攻击 Wave 02 · Steam#1 SteamHazard x=186.50 动作=Timing 执行窗口=180.11..196.33 预警起点=166.86 预警=1.34s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 03 · Drop#1 FallingObjectHazard x=259.63 动作=Timing 执行窗口=253.23..269.46 预警起点=233.68 预警=1.34s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 04 · Cable#1 ElectricArcHazard x=309.21 动作=Crouch 执行窗口=302.81..318.74 预警起点=289.56 预警=1.34s 持续=0.48s lead=0.00 startsHigh=True low=0.58 high=1.85 damageCore=(8.24, 0.41)
- 攻击 Wave 05 · Crane#1 CraneHazard x=527.83 动作=Timing 执行窗口=521.43..537.66 预警起点=503.94 预警=1.34s 持续=0.92s lead=0.29 横扫吊载
- 攻击 Wave 06 · Drop#1 FallingObjectHazard x=610.51 动作=Timing 执行窗口=604.11..620.34 预警起点=584.56 预警=1.34s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 07 · Cable#1 ElectricArcHazard x=670.29 动作=Jump 执行窗口=663.89..679.83 预警起点=650.65 预警=1.34s 持续=0.48s lead=0.00 startsHigh=False low=0.58 high=1.85 damageCore=(8.24, 0.41)
- 攻击 Wave 08 · High#1 SkateboardHazard x=712.79 动作=Crouch 执行窗口=706.39..722.62 预警起点=688.02 预警=1.34s 持续=0.78s lead=0.35 startsHigh=True
- 攻击 Wave 09 · Cable#1 ElectricArcHazard x=760.29 动作=Jump 执行窗口=753.89..769.83 预警起点=740.65 预警=1.34s 持续=0.48s lead=0.00 startsHigh=False low=0.58 high=1.85 damageCore=(8.24, 0.41)
- 需起跳断口 x=193.63..201.48 宽=7.85m
- 异常断口 x=209.08..233.16 宽=24.08m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 异常断口 x=224.54..248.63 宽=24.08m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
| 14_SUNSETRELAY | 10 | 10 | 0 | 6 | 0 |

### 14_SUNSETRELAY 明细
- 攻击 Wave 01 · Steam#1 SteamHazard x=105.71 动作=Timing 执行窗口=99.31..115.54 预警起点=86.95 预警=1.28s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 02 · Crane#1 CraneHazard x=169.43 动作=Timing 执行窗口=163.04..179.26 预警起点=146.42 预警=1.28s 持续=0.92s lead=0.29 横扫吊载
- 攻击 Wave 03 · Drop#1 FallingObjectHazard x=239.43 动作=Timing 执行窗口=233.04..249.26 预警起点=214.36 预警=1.28s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 04 · Crane#1 CraneHazard x=281.93 动作=Timing 执行窗口=275.54..291.76 预警起点=258.92 预警=1.28s 持续=0.92s lead=0.29 横扫吊载
- 攻击 Wave 05 · Steam#1 SteamHazard x=367.43 动作=Timing 执行窗口=361.04..377.26 预警起点=348.67 预警=1.28s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 06 · Drop#1 FallingObjectHazard x=409.53 动作=Timing 执行窗口=403.14..419.36 预警起点=384.46 预警=1.28s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 07 · Cable#1 ElectricArcHazard x=545.63 动作=Jump 执行窗口=539.23..555.16 预警起点=526.86 预警=1.28s 持续=0.48s lead=0.00 startsHigh=False low=0.58 high=1.85 damageCore=(8.24, 0.41)
- 攻击 Wave 08 · Steam#1 SteamHazard x=672.39 动作=Timing 执行窗口=665.99..682.22 预警起点=653.63 预警=1.28s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 09 · Drop#1 FallingObjectHazard x=733.47 动作=Timing 执行窗口=727.08..743.30 预警起点=708.40 预警=1.28s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 10 · Steam#1 SteamHazard x=778.47 动作=Timing 执行窗口=772.08..788.30 预警起点=759.71 预警=1.28s 持续=0.76s lead=0.00 竖向蒸汽
- 断口 x=179.37..225.93 宽=46.56m 由 RooftopUpdraft 衔接（不按裸跳跃跨度判定）
- 异常断口 x=303.93..327.65 宽=23.72m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 异常断口 x=334.85..358.93 宽=24.08m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 断口 x=373.93..391.03 宽=17.10m 由 RooftopLift 衔接（不按裸跳跃跨度判定）
- 异常断口 x=440.63..460.63 宽=20.00m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
- 异常断口 x=319.39..343.47 宽=24.08m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核
| 15_LONGSHADOWS | 10 | 10 | 1 | 5 | 0 |

### 15_LONGSHADOWS 明细
- 低空通道 Low clearance duct x=439.00..448.50 长=9.50 安全高度=1.45
- 攻击 Wave 01 · Drop#1 FallingObjectHazard x=123.44 动作=Timing 执行窗口=117.04..133.27 预警起点=99.25 预警=1.22s 持续=0.82s lead=0.43 落地坠物
- 攻击 Wave 02 · Steam#1 SteamHazard x=165.94 动作=Timing 执行窗口=159.54..175.77 预警起点=148.05 预警=1.22s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 03 · High#1 SkateboardHazard x=254.00 动作=Crouch 执行窗口=247.60..263.83 预警起点=230.98 预警=1.22s 持续=0.78s lead=0.35 startsHigh=True
- 攻击 Wave 04 · Steam#1 SteamHazard x=307.50 动作=Timing 执行窗口=301.10..317.33 预警起点=289.61 预警=1.22s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 05 · Steam#1 SteamHazard x=482.40 动作=Timing 执行窗口=476.00..492.23 预警起点=464.51 预警=1.22s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 06 · High#1 SkateboardHazard x=566.88 动作=Crouch 执行窗口=560.48..576.71 预警起点=543.86 预警=1.22s 持续=0.78s lead=0.35 startsHigh=True
- 攻击 Wave 07 · Crane#1 CraneHazard x=608.90 动作=Timing 执行窗口=602.50..618.73 预警起点=586.76 预警=1.22s 持续=0.92s lead=0.29 横扫吊载
- 攻击 Wave 08 · Steam#1 SteamHazard x=651.40 动作=Timing 执行窗口=645.00..661.23 预警起点=633.51 预警=1.22s 持续=0.76s lead=0.00 竖向蒸汽
- 攻击 Wave 09 · Cable#1 ElectricArcHazard x=703.90 动作=Jump 执行窗口=697.50..713.44 预警起点=686.01 预警=1.22s 持续=0.48s lead=0.00 startsHigh=False low=0.58 high=1.85 damageCore=(8.24, 0.41)
- 攻击 Wave 10 · High#1 SkateboardHazard x=863.21 动作=Crouch 执行窗口=856.81..873.04 预警起点=840.19 预警=1.22s 持续=0.78s lead=0.35 startsHigh=True
- 通道 x=439.00..448.50 邻近波次 Wave 05 · Steam ArmX=430.40 ⇒ #1 +52.0→x=482.40 预警@464.51
- 需起跳断口 x=314.00..321.85 宽=7.85m
- 需起跳断口 x=329.45..337.72 宽=8.27m
- 需起跳断口 x=344.92..353.53 宽=8.62m
- 需起跳断口 x=360.93..369.00 宽=8.07m
- 异常断口 x=758.21..778.21 宽=20.00m 超过满蓄跨距 11.2m 且未发现衔接机制，需复核

## 疑似无解 / 需复核组合（0 条）

- 静态检查未发现互斥动作重叠。仍需 Play Mode 复核。
