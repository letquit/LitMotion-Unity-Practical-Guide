using LitMotion;
using PrimeTween; // 💡 仅用于语法对照，非运行时依赖
using UnityEngine;

/// <summary>
/// LitMotion Punch 动画示例：演示弹簧阻尼模型的标量冲击与手动绑定。
/// 
/// 💡 教学定位：
///   展示 LMotion.Punch 与 LMotion.Create 的本质区别：Punch 是围绕中心值的衰减振荡；
///   通过 PrimeTween 对照，揭示“标量驱动 vs 向量驱动”的设计哲学分野；
///   保留手动 Bind 以强调 Punch 场景下语义绑定的局限性及手动控制的必要性。
/// </summary>
public class Example3 : MonoBehaviour
{
    [SerializeField] private Transform target; // 💡 冲击动画目标 Transform

    /// <summary>
    /// 安全初始化：确保 target 引用在 Start 执行前有效。
    /// </summary>
    private void Awake()
    {
        if (target == null) target = transform;
    }

    private void Start()
    {
        // 💡 记录初始位置作为 Punch 的中心基准点
        //   Punch 动画围绕此值上下振荡，最终回归该值（阻尼收敛）；
        //   与 LMotion.Create(start, end) 的“起点→终点”线性插值有本质不同。
        float center = target.localPosition.y;

        // 💡 LMotion.Punch.Create(center, strength, duration)
        //   center: 振荡中心值（通常为当前属性值）；
        //   strength: 初始冲击幅度（正负双向偏移量）；
        //   duration: 振荡衰减至静止的总时长；
        //   返回 Tween<float>，其插值结果 = center + strength * sin(...) * exp(-damping * t)。
        LMotion.Punch.Create(center, 0.35f, 1.1f)
            .WithFrequency(10)      // 💡 振荡频率：每秒完整周期数，值越高抖动越密集
            .WithDampingRatio(0.2f) // 💡 阻尼比：0=无阻尼（永续振荡），1=临界阻尼（最快归零无过冲）
                                    //   0.2f 表示欠阻尼，允许数次过冲后平滑收敛，增强打击感
            .Bind(y =>              // 💡 手动绑定：将标量振荡结果写入 target.localPosition.y
            {
                Vector3 lp = target.localPosition;
                lp.y = y;           //   仅修改 Y 分量，保留 X/Z 不变
                target.localPosition = lp;
            })
            .AddTo(target);         // 💡 生命周期绑定：target 销毁时自动取消 Punch 动画
        
        // 💡 PrimeTween 功能等价写法对照：
        //   var punchDir = target.up;
        //   Tween.PunchLocalPosition(target, strength: punchDir * 0.35f, duration: 1.1f, frequency: 10);
        //
        // 💡 范式差异深度解析：
        //   PrimeTween 采用“向量驱动”：strength 是 Vector3，API 内部直接操作 Transform.position；
        //     - 优点：一行代码完成方向+幅度+绑定，适合标准位移冲击；
        //     - 缺点：无法绑定非 Transform 属性（如 Material.float、ECS Component），
        //             方向固定为世界/局部坐标轴，难以实现曲线轨迹或复合属性冲击。
        //   
        //   LitMotion 采用“标量驱动”：Punch 仅产生 float 振荡值，绑定完全由用户控制；
        //     - 优点：同一 Punch 模板可绑定 PositionY、ScaleX、AudioVolume、Shader Float 等任意属性；
        //             支持多属性联动（如同时 Punch Scale 和 Rotation）；
        //             可与 R3/UniTask 无缝集成，作为响应式流的数据源；
        //     - 代价：需手动编写 Bind lambda（此处无法使用 BindToLocalPositionY，因 Punch 语义特殊）。
        //   
        // 💡 为何 Punch 不提供 BindToLocalPositionY 扩展？
        //   Punch 的“中心值+强度”语义与普通 Tween 的“起点→终点”不同，
        //   通用语义绑定可能误导用户忽略 center 参数的物理意义；
        //   保留手动 Bind 强制开发者理解 Punch 的值驱动本质，避免误用。
    }
}