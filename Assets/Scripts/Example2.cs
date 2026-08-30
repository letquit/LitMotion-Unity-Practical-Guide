using LitMotion;
using LitMotion.Extensions; // 💡 提供 BindToLocalScaleX 等语义化绑定扩展
using PrimeTween;            // 💡 仅用于语法对照，非运行时依赖
using UnityEngine;

/// <summary>
/// LitMotion 高级配置示例：演示延迟、循环、缓动与语义绑定的流式组合。
/// 
/// 💡 教学定位：
///   在 Example1 基础绑定之上，展示多参数配置的声明式表达；
///   通过 PrimeTween 对照，强化“值驱动 vs 目标驱动”的范式差异认知；
///   所有配置方法均为结构体扩展，全程零 GC 分配。
/// </summary>
public class Example2 : MonoBehaviour
{
    [SerializeField] private Transform target; // 💡 动画目标 Transform

    /// <summary>
    /// 安全初始化：确保 target 引用在 Start 执行前有效。
    /// </summary>
    private void Awake()
    {
        if (target == null) target = transform;
    }

    private void Start()
    {
        // 💡 值驱动起点：从当前 localScale.x 读取初始值，避免硬编码
        //   LMotion.Create(start, end, duration) 创建 Tween<float>，
        //   后续所有 With* 方法返回新配置结构体（不可变），原对象不变；
        //   这种 Builder Pattern 保证配置过程无副作用、可安全复用模板。
        LMotion.Create(target.localScale.x, 1.25f, 0.5f)
            .WithDelay(0.15f)               // 💡 启动延迟：动画开始前等待 0.15 秒
            .WithLoops(2, LoopType.Yoyo)    // 💡 循环配置：执行 2 次，Yoyo 模式（正向→反向→正向）
            .WithEase(LitMotion.Ease.OutQuad) // 💡 缓动曲线：OutQuad 使动画结尾减速，增强质感
            .BindToLocalScaleX(target)      // 💡 语义绑定：零分配将 float 插值结果写入 target.localScale.x
            .AddTo(target);                 // 💡 生命周期绑定：target 销毁时自动取消动画
        
        // 💡 PrimeTween 功能等价写法对照：
        //   Tween.LocalScaleX(target, endValue: 1.25f, duration: 0.5f, startDelay: 0.15f, cycles: 2,
        //       cycleMode: CycleMode.Yoyo, ease: PrimeTween.Ease.OutQuad);
        //
        // 💡 范式差异解析：
        //   PrimeTween 采用“单方法全参数”设计，所有配置压缩在一个构造函数调用中；
        //   LitMotion 采用“链式配置”设计，每个 With* 方法职责单一、顺序自由、可读性强；
        //   当配置项增多时，LitMotion 的链式写法保持线性增长，而 PrimeTween 的参数列表迅速膨胀；
        //   更重要的是，LitMotion 的 Tween<float> 可在 Bind 前被存储、传递、组合，
        //   而 PrimeTween 的 Tween 对象已与目标强耦合，难以脱离具体 Transform 复用。
    }
}