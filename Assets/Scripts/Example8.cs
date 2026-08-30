using System.Collections;       // 💡 IEnumerator / YieldInstruction 所在命名空间
using LitMotion;
using LitMotion.Extensions;     // 💡 提供 BindToLocalScale 语义绑定扩展
using UnityEngine;

/// <summary>
/// LitMotion + Coroutine 兼容示例：演示 ToYieldInstruction() 桥接传统协程。
/// 
/// 💡 教学定位：
///   展示 MotionHandle → YieldInstruction 的转换，使 Tween 可被 yield return；
///   对比 Example6（UniTask）和 Example7（R3），凸显协程作为“最低公分母”集成方式的价值；
///   保留 AddTo(target) 确保即使协程被中断，动画仍能安全清理。
/// </summary>
public class Example8 : MonoBehaviour
{
    [SerializeField] private Transform target; // 💡 缩放动画目标

    /// <summary>
    /// 安全初始化：确保 target 引用在 Start 执行前有效。
    /// </summary>
    private void Awake()
    {
        if (target == null) target = transform;
    }

    private void Start()
    {
        // 💡 启动协程驱动顺序动画序列
        StartCoroutine(CoroutineWaitMotion());
    }
    
    /// <summary>
    /// 协程驱动的缩放序列：OutBack 放大 → InOutQuad 缩回单位尺寸。
    /// 💡 IEnumerator 是 Unity 最原始的异步原语，所有版本均支持；
    ///    ToYieldInstruction() 使其能与 LitMotion 互操作，无需重构为 async。
    /// </summary>
    private IEnumerator CoroutineWaitMotion()
    {
        // 💡 缓存初始缩放，避免动画间状态漂移
        Vector3 scale0 = target.localScale;
        
        // ━━━ 第一段：放大至 1.2 倍 ━━━
        // BindToLocalScale：零分配写入 target.localScale；
        // AddTo(target)：target 销毁时自动 Cancel，防止协程泄漏后继续写入；
        // 💡 注意：AddTo 与 ToYieldInstruction 职责正交：
        //   - AddTo 管“生命周期安全”（对象销毁时停动画）；
        //   - ToYieldInstruction 管“时序同步”（协程等待动画完成）。
        MotionHandle hGrow = LMotion.Create(scale0, scale0 * 1.2f, 0.8f)
            .WithEase(LitMotion.Ease.OutBack)      // 💡 过冲缓动，模拟弹性放大效果
            .BindToLocalScale(target)
            .AddTo(target);

        // 💡 ToYieldInstruction() 将 MotionHandle 转为 CustomYieldInstruction：
        //   - 内部每帧检查 MotionHandle.IsPlaying；
        //   - IsPlaying == true 时 keepWaiting = true，协程暂停；
        //   - 动画完成/取消时 keepWaiting = false，协程恢复；
        //   - 全程零 GC Alloc（CustomYieldInstruction 为结构体友好类型）。
        yield return hGrow.ToYieldInstruction();
        
        // ━━━ 第二段：缩回 Vector3.one ━━━
        // 💡 从当前实际 localScale 出发（而非 scale0 * 1.2f），
        //    若第一段被中途取消或 target 被外部修改，仍能平滑接续；
        //    这是防御性编程的关键实践。
        MotionHandle hShrink = LMotion.Create(target.localScale, Vector3.one, 0.65f)
            .WithEase(LitMotion.Ease.InOutQuad)    // 💡 平滑加减速，适合收缩收尾
            .BindToLocalScale(target)
            .AddTo(target);

        yield return hShrink.ToYieldInstruction();
        
        // 💡 协程结束点：两段动画均完成后自然退出；
        //    若 GameObject 在过程中被销毁，AddTo 已确保动画停止，
        //    协程本身也会被 Unity 自动终止，无残留风险。
    }
}