# Unity 导入

StylizedPirateSword.fbx 使用平面着色，模型最长轴包围盒约 1.2 米，整体中心位于原点。保留源模型 UV 和材质分区。原始 PBR 贴图位于 textures。

| FBX 材质 | Base Map | Normal Map | Metallic / Smoothness |
| --- | --- | --- | --- |
| mesing | Sablja_LOW_mesing_BaseColor.png | Sablja_LOW_mesing_Normal.png | unity/mesing_metallic_smoothness.png |
| secivo | Sablja_LOW_secivo_BaseColor.png | Sablja_LOW_secivo_Normal.png | unity/secivo_metallic_smoothness.png |
| koza | Sablja_LOW_koza_BaseColor.png | Sablja_LOW_koza_Normal.png | unity/koza_metallic_smoothness.png |

导入 Normal Map 时将 Texture Type 设为 Normal map。金属度贴图关闭 sRGB，使用 alpha 作为 Smoothness。URP Lit 或 Standard 材质可手动关联这些贴图，具体材质效果取决于项目渲染管线。
