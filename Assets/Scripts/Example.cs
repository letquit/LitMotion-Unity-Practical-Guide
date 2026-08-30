using System;
using UnityEngine;
using LitMotion;
using LitMotion.Extensions; // 💡 提供 BindToPositionY 等语义化绑定扩展方法
using System.Collections;
using PrimeTween; // 💡 用于语法对照，非 LitMotion 依赖

/// <summary>
/// LitMotion 基础用法示例：演示值驱动动画与语义化绑定的核心范式。
/// 
/// 💡 类设计意图：
///   最小化场景聚焦于“创建 → 配置 → 绑定 → 生命周期管理”四步流程；
///   保留 PrimeTween 对照代码，直观呈现 LitMotion 的 API 设计哲学差异；
///   注释中的手动 Bind 版本揭示 Extension Binding 的底层机制。
/// </summary>
public class Example : MonoBehaviour
{
    [SerializeField] private Transform target; // 💡 动画目标，支持运行时动态赋值

    /// <summary>
    /// 安全初始化：确保 target 引用始终有效。
    /// 
    /// 💡 Awake 中赋值的必要性：
    ///   Start 中创建动画时需立即访问 target.position；
    ///   若未在 Inspector 赋值，Awake 回退至自身 Transform，避免 NullReferenceException；
    ///   此模式使组件既可拖拽配置，也可纯代码实例化使用。
    /// </summary>
    private void Awake()
    {
        if (target == null) target = transform;
    }

    private void Start()
    {
        // 💡 值驱动设计的体现：动画操作的是 float 值，而非直接操作 Transform
        //   startY/endY 为纯数值，与具体绑定目标解耦；
        //   同一动画模板可复用于 PositionY、ScaleY、Alpha 等任意 float 属性。
        float startY = target.position.y;
        float endY = startY + 2f;

        // 💡 【教学对照】手动 Bind 版本（已注释）：
        //   LMotion.Create(startY, endY, 1f)
        //       .WithEase(Ease.InOutSine)
        //       .Bind(y => { ... })  ← 用户显式捕获 target 并修改 position.y
        //       .AddTo(target);
        //   
        //   此版本揭示了 LitMotion 的本质：Tween<float> 仅产生插值结果，
        //   Bind() 是将结果“投射”到目标属性的通用接口；
        //   缺点：闭包捕获 target 产生 GC Alloc，且代码冗长易出错。

        // 💡 【推荐写法】语义化绑定版本：
        //   BindToPositionY 是 LitMotion.Extensions 提供的扩展方法，
        //   内部以零分配方式将 Tween<float> 绑定至 Transform.position.y；
        //   无闭包、无 GC、类型安全，且语义清晰表达“动画目标是 Y 轴位置”。
        LMotion.Create(startY, endY, 1f)
            .WithEase(LitMotion.Ease.InOutSine) // 💡 显式命名空间避免与 PrimeTween.Ease 冲突
            .BindToPositionY(target)            // 💡 零分配语义绑定，替代手动 Bind 闭包
            .AddTo(target);                     // 💡 生命周期绑定：target 销毁时自动取消动画
        
        // 💡 PrimeTween 语法对照：
        //   Tween.PositionY(target, endValue: endY, duration: 1f, ease: PrimeTween.Ease.InOutSine);
        //   
        //   两者功能等价，但设计哲学不同：
        //   - PrimeTween: Target-Based（目标驱动），API 围绕“对谁做什么”组织；
        //   - LitMotion: Value-Based（值驱动），API 围绕“值如何变化+如何应用”分离；
        //   LitMotion 的值驱动模型使其天然支持 R3/UniTask 集成、自定义插值器、
        //   以及非 Unity 对象（如网络同步变量、ECS Component）的动画驱动。
    }
}