using LitMotion;
using PrimeTween; // 💡 仅用于语法对照，非运行时依赖
using UnityEngine;

/// <summary>
/// LitMotion Shake 动画示例：演示确定性噪声驱动的标量震动与手动绑定。
/// 
/// 💡 教学定位：
///   展示 LMotion.Shake 与 LMotion.Punch 的本质区别：Shake 是双向随机振荡，Punch 是单向衰减冲击；
///   WithRandomSeed 确保震动波形跨设备/跨重启完全一致，解决程序化动画的调试痛点；
///   通过 PrimeTween 对照，揭示“标量噪声 vs 向量强度”的设计哲学分野。
/// </summary>
public class Example4 : MonoBehaviour
{
    [SerializeField] private Transform target; // 💡 震动动画目标 Transform

    /// <summary>
    /// 安全初始化：确保 target 引用在 Start 执行前有效。
    /// </summary>
    private void Awake()
    {
        if (target == null) target = transform;
    }

    private void Start()
    {
        // 💡 记录初始位置作为 Shake 的中心基准点
        //   Shake 围绕此值双向随机偏移，最终回归该值（阻尼收敛）；
        //   与 Punch 的“单向冲击+回弹”不同，Shake 无明确方向性，更适合持续扰动效果。
        float center = target.localPosition.x;

        // 💡 LMotion.Shake.Create(center, strength, duration)
        //   center: 振动中心值（通常为当前属性值）；
        //   strength: 噪声振幅上限（实际偏移 ∈ [-strength, +strength]）；
        //   duration: 噪声衰减至静止的总时长；
        //   内部使用 Perlin/Simplex 噪声 × 指数衰减包络，非简单 Random.Range。
        LMotion.Shake.Create(center, 0.2f, 1.35f)
            .WithFrequency(12)       // 💡 噪声频率：控制抖动密度，值越高细节越丰富
            .WithDampingRatio(0.25f) // 💡 阻尼比：控制衰减速率，0.25f 允许数次明显振荡后平滑归零
            .WithRandomSeed(42)      // 💡 确定性种子：相同 seed → 相同噪声序列 → 跨平台/跨会话波形一致
                                     //   未设置时默认使用 System.Environment.TickCount，每次运行结果不同；
                                     //   对网络同步、录像回放、自动化测试等场景至关重要。
            .Bind(x =>               // 💡 手动绑定：将标量噪声结果写入 target.localPosition.x
            {
                Vector3 lp = target.localPosition;
                lp.x = x;            //   仅修改 X 分量，保留 Y/Z 不变
                target.localPosition = lp;
            })
            .AddTo(target);          // 💡 生命周期绑定：target 销毁时自动取消 Shake 动画
        
        // 💡 PrimeTween 功能等价写法对照：
        //   Tween.ShakeLocalPosition(target, strength: new Vector3(0.2f, 0f, 0f), duration: 1.35f, frequency: 12);
        //
        // 💡 范式差异深度解析：
        //   PrimeTween 采用“向量强度”：strength 是 Vector3，API 内部直接操作 Transform.position；
        //     - 优点：一行代码完成三轴震动配置，适合标准位移抖动；
        //     - 缺点：① 无法指定随机种子，每次运行波形不可复现；
        //             ② 无法绑定非 Transform 属性（如 Shader Float、Audio Pitch）；
        //             ③ 三轴耦合，难以实现单轴独立噪声或异构属性联动。
        //   
        //   LitMotion 采用“标量噪声 + 显式种子”：
        //     - 优点：① WithRandomSeed 保证确定性，支持调试/同步/回放；
        //             ② 同一 Shake 模板可绑定任意 float 属性，复用性强；
        //             ③ 多轴震动可通过多个独立 Shake + Sequence 组合，各轴频率/阻尼/种子解耦；
        //     - 代价：需手动编写 Bind lambda（Shake 语义特殊，不提供通用语义绑定扩展）。
        //   
        // 💡 为何 Shake 不提供 BindToLocalPositionX 扩展？
        //   Shake 的“中心值+强度+种子”三元组构成完整语义，省略任一参数均可能导致误用；
        //   保留手动 Bind 强制开发者显式处理 center 读取与分量写入，避免隐式假设导致的瞬移或轴向错误。
    }
}