# Unity 导入

AncientBattleWornSword.fbx 使用平面着色，模型最长轴包围盒约 1.2 米，整体中心位于原点。保留源模型 UV 和材质分区。FBX 中包含贴图，完整 PBR 贴图另存于 textures。

| FBX 材质 | Base Map | Normal Map | Metallic / Smoothness |
| --- | --- | --- | --- |
| Material | texture_00.png | texture_02.png | unity/metallic_smoothness_01.png |
| Material_1 | texture_03.png | texture_05.png | unity/metallic_smoothness_04.png |
| Material_2 | texture_06.png | texture_08.png | unity/metallic_smoothness_07.png |
| Material_3 | texture_03.png | texture_05.png | unity/metallic_smoothness_04.png |

Material_2 的原始 texture_07.png 红通道可用于 Occlusion。导入 Normal Map 时将 Texture Type 设为 Normal map。金属度贴图关闭 sRGB，使用 alpha 作为 Smoothness。URP Lit 或 Standard 材质可手动关联这些贴图，具体材质效果取决于项目渲染管线。
