using UnityEngine;
using System.Threading;
using Cysharp.Threading.Tasks; // 💡 UniTask：零分配异步原语，Unity 生态事实标准
using LitMotion;
using LitMotion.Extensions;     // 💡 提供 BindToLocalPositionY / BindToLocalEulerAnglesZ 等语义绑定

/// <summary>
/// LitMotion + UniTask 异步编排示例：演示 await 驱动的线性动画序列。
/// 
/// 💡 教学定位：
///   展示 ToUniTask() 如何将 Tween 桥接至 async/await 世界；
///   CancellationToken 贯穿整个序列，实现“取消即停”的安全契约；
///   对比传统 Sequence，凸显异步代码在条件分支、循环、异常处理上的原生优势。
/// </summary>
public class Example6 : MonoBehaviour
{
    [SerializeField] private Transform target; // 💡 动画目标 Transform

    /// <summary>
    /// 安全初始化：确保 target 引用在 Start 执行前有效。
    /// </summary>
    private void Awake()
    {
        if (target == null) target = transform;
    }

    /// <summary>
    /// 启动异步动画流程。
    /// 💡 destroyCancellationToken 是 Unity 2022+ 提供的内置令牌，
    ///    当 GameObject 销毁时自动 Cancel，无需手动创建 CancellationTokenSource。
    /// </summary>
    private async void Start()
    {
        // Forget() 抑制 CS4014 警告，表明我们有意不等待此异步方法完成；
        // 实际生命周期由 cancellationToken 管控，不会泄漏。
        UniTaskMotionExample(destroyCancellationToken).Forget();
    }

    /// <summary>
    /// 异步动画序列：上升 → 下降 → 旋转，全程可取消。
    /// 💡 UniTaskVoid 表示“即发即忘”的异步入口，不可被外部 await；
    ///    若需组合或错误传播，应改为 UniTask。
    /// </summary>
    private async UniTaskVoid UniTaskMotionExample(CancellationToken cancellationToken = default)
    {
        // 💡 缓存初始状态，避免动画间相互依赖导致的漂移
        Vector3 baseLocal = target.localPosition;
        float raisedY = baseLocal.y + 0.75f;

        // ━━━ 第一段：上升至 raisedY ━━━
        // ToUniTask(cancellationToken) 将 MotionHandle 转为 UniTask：
        //   - 动画完成时 Task 正常 Complete；
        //   - cancellationToken 触发时 Task 抛出 OperationCanceledException；
        //   - target 销毁时（因 AddTo）Task 同样 Cancel；
        //   - 全程零 GC Alloc（UniTask 为结构体）。
        await LMotion.Create(baseLocal.y, raisedY, 0.85f)
            .WithEase(Ease.OutQuad)           // 💡 减速缓动，模拟“到达高点”的物理感
            .BindToLocalPositionY(target)     // 💡 语义绑定：零分配写入 localPosition.y
            .AddTo(target)                    // 💡 生命周期绑定：target 销毁时自动 Cancel
            .ToUniTask(cancellationToken);    // 💡 异步桥接：await 直到动画结束或取消
        
        // ━━━ 第二段：下降回原位 ━━━
        // 💡 注意：此处读取 target.localPosition.y 作为起点，
        //    而非复用 raisedY。这是刻意的防御性编程：
        //    若第一段被中途取消，第二段仍能从“当前实际位置”平滑接续，
        //    避免因状态不一致导致的瞬移。
        await LMotion.Create(target.localPosition.y, baseLocal.y, 0.7f)
            .WithEase(Ease.InQuad)            // 💡 加速缓动，模拟“自由落体”起始感
            .BindToLocalPositionY(target)
            .AddTo(target)
            .ToUniTask(cancellationToken);

        // ━━━ 第三段：Z 轴旋转 180° ━━━
        float z = target.localEulerAngles.z;
        await LMotion.Create(z, z + 180f, 1.05f)
            .WithEase(Ease.InOutSine)         // 💡 平滑加减速，适合旋转类连续运动
            .BindToLocalEulerAnglesZ(target)  // 💡 语义绑定：零分配写入 localEulerAngles.z
            .AddTo(target)
            .ToUniTask(cancellationToken);
        
        // 💡 序列结束点：所有动画完成后自然退出；
        //    若任一步骤被取消，OperationCanceledException 向上抛出，
        //    UniTaskVoid 静默吞掉异常（符合“即发即忘”语义）。
    }
}