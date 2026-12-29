# V2 柜体正面分层
均为透明 PNG，与原图共用左上原点。Preview.html 是离线美术预演。原图和运行包未替换。

- Wardrobe 128×128。Base 空柜，Display 为整组衣物示意。Left、Right 分别向外平移 0–50 px 后用 Mask 的 alpha 裁切。衣物不随门板移动。
- Locker 128×256。门片同上，最大行程 40 px。Busy 独立占用灯，叠在最上层。演示只在滑动期间亮灯。
- Rack 与 Armor 按 Storage 原图尺寸导出。Base 上叠装备，Mask 白色区域允许显示，透明部分遮挡。Frame 可用作前景遮挡层。Anchors.csv 为原图像素，向右、向下为正，按从左到右编号。MaxWidth 和 MaxHeight 为示意外接框，内容保持比例。
- 仅正面。装备轮廓仅用于检查，未嵌入底图。侧面、背面沿用原静态素材。
