# 侧面步态预览

状态：造型方向已由用户确认；本次只交付动态观感预览，等待用户判断自然程度，不发布安装包。

## 盆贴合修订

最新文件为 walk-preview-hat-fit.gif 和 walk-preview-hat-fit.mp4，原 walk-preview.gif 保留作对照。

按用户要求缩小并下移盆：侧面盆宽从 158 调为 143，盆高从 63 调为 58，盆沿位置下移 15 个画布像素。盆沿与头发有少量遮挡重叠，隐藏被盆盖住的发箍和呆毛；头和盆使用同一旋转变换，避免动态分离。正面停步同样独立拟合盆，戴盆与摘盆使用相同身体图像和大小。

已检查正面、左行与右行帧，选定行走帧接缝中央连续取样未出现白色背景像素；重新导出 160 帧、25 fps 无限循环 GIF。当前仍是预览，不替换安装包。

- walk-preview.gif：6.4 秒循环，640×610，25 帧/秒，共 160 帧。上排戴盆，下排摘盆；包含向右行走、正面停步、向左行走和停步。
- walk-preview.mp4：同内容的高清播放版本。
- parts-green.png：内置 image_gen 生成的侧面分层素材，WPF 加载时转为透明。身份依据为已确认的 turnaround.png 与用户新提供的 no-hat-reference.jpg。
- 实际播放/逐帧渲染代码：previews/side-walk/Program.cs；运行 open-preview.ps1 可打开带暂停按钮的独立 WPF 预览窗口。

## 本次处理

行走使用单眼可见的真正侧面，向左整体对应翻转；头、后发、裙装、手臂、前后脚、鱼尾和盆分层。近脚和远脚相差半个周期。支撑阶段脚底保持水平，脚在角色内部后移的速度与角色前进速度相抵；抬脚阶段小幅抬起并收回。身体起伏约 1.6 像素，头发与鱼尾有轻微滞后摆动，盆晃动幅度较小。

## 已验证的技术结果

- 独立 WPF 预览编译：0 警告、0 错误；逐帧渲染退出码 0。
- 生成 160 张实际渲染帧，159 张相较首帧有变化；不是用单张图代替动态预览。
- 编码后的 GIF 为 160 帧、每帧 40 毫秒、无限循环；MP4 正常编码。
- 右行首个支撑阶段前 10 帧，支撑鞋底内部取样区域没有发生位移或颜色变化；技术检查只覆盖这一支撑阶段，不代替对完整步态自然程度的审阅。
- 已检查右行、左行、戴盆、摘盆与停步帧的完整显示、腿部比例及拼接。

用户尚未确认本次步幅、速度、停转衔接与整体观感。正式桌宠工程和已交付安装包未改变。

## 侧面分层最终生成提示词

Use case: stylized-concept. Production asset: exact 3 columns by 3 rows CUTOUT PARTS atlas for the RIGHT SIDE PROFILE character in reference image 1 (rightmost figure). Reference image 2 supplies identity details under the removable basin. Preserve approved proportions and illustration style exactly: blue gradient wavy hair, frilly maid headband, blue bow, fin ear, gold-trimmed navy maid dress with white whale apron, big fish tail, tiny dark shoes with almost no visible leg. All nine cells have flat solid bright GREEN RGB(0,255,0) background, no grid lines, no labels, no shadows. One complete ISOLATED PART per equal square cell with margin. Every part faces strictly RIGHT (90-degree profile, just one visible eye, nose profile). Reading order: (1) ONLY complete right-side HEAD with face, one blue eye, fringe and short bob side locks, fin ear, complete headband and ahoge, no hat, NO long flowing back hair, no body; (2) ONLY long wavy BACK HAIR seen in right profile, a fluffy curved blue gradient mass flowing behind to the LEFT, with open green space on its RIGHT edge for the face and body, no face/body/headband/tail; (3) ONLY right-profile DRESS TORSO AND SKIRT with white apron facing to RIGHT, navy gold-trimmed skirt, white ruffle hem, NO head, NO arms, NO legs; (4) ONLY NEAR ARM in right profile, navy puffy sleeve, white cuff and tiny round hand, shoulder-to-hand; (5) ONLY FAR ARM matching it; (6) ONLY one tiny side-view dark rounded SHOE with a very short white ankle above, toe pointing RIGHT and horizontal flat sole; (7) ONLY matching other tiny side-view SHOE pointing RIGHT; (8) ONLY the big curved FISH TAIL, dark navy/blue with fin at LEFT and narrow attachment at RIGHT, matching reference side profile and trailing behind toward LEFT; (9) ONLY the upside-down SILVER BASIN HAT in reference image 1, WIDE SHALLOW rounded dome and brim, no character. Strict cutout puppet parts, NOT full characters or nine poses. Same consistent clean hand-drawn anime shading as approved image, no 3D. Keep body squat, ankle extremely short. Ensure complete connected shapes in each cell and ample pure green separation. Do not add outlines around cells.
