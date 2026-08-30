using LitMotion;
using UnityEngine;
using R3;                     // 💡 R3：Unity 专用响应式扩展库，零分配、高性能
using TMPro;                  // 💡 TextMeshPro UI 文本组件
using UnityEngine.UI;         // 💡 Unity UI Image 组件
using LitMotion.Extensions;   // 💡 提供 Bind 扩展（本例未直接使用，但为项目惯例保留）
// 💡 注意：PrimeTween using 已移除，本例纯 LitMotion + R3 实现，无对照依赖

/// <summary>
/// LitMotion + R3 响应式动画示例：演示 ToObservable() 驱动的多路复用动画流。
/// 
/// 💡 教学定位：
///   展示 Tween → IObservable<float> 的转换，使动画成为可组合的数据源；
///   同一时间基线驱动 Scale、Position、Fill、Text 四种异构属性，零冗余插值；
///   Select/DistinctUntilChanged 等 R3 操作符实现派生状态的声明式计算。
/// </summary>
public class Example7 : MonoBehaviour
{
    [SerializeField] private Transform target;              // 💡 缩放动画目标
    [SerializeField] private Transform r3AccentTransform;   // 💡 装饰元素（做圆周运动）
    [SerializeField] private Image r3ChargeFill;            // 💡 充能进度条填充
    [SerializeField] private TMP_Text r3ChargeLabel;        // 💡 充能百分比标签
    
    private Vector3 r3AccentBaseLocalPosition; // 💡 装饰元素基准位置（Awake 中缓存）
    
    /// <summary>
    /// 安全初始化：缓存基准值，避免运行时重复访问 Transform。
    /// </summary>
    private void Awake()
    {
        if (target == null) target = transform;
        r3AccentBaseLocalPosition = r3AccentTransform.localPosition;
    }

    private void Start()
    {
        // ━━━ 定义缩放起止值（仅用于第一个订阅者） ━━━
        Vector3 scaleStart = target.localScale;
        Vector3 scaleEnd = scaleStart * 1.18f;

        // 💡 核心：ToObservable() 将 Tween<float> 转为 IObservable<float>
        //   - 不执行任何绑定，仅产生 [0→1] 的归一化时间流；
        //   - 内部使用 R3 的 Subject 机制，支持多播（多个 Subscribe 共享同一插值）；
        //   - 生命周期由后续 AddTo(this) 管控，this 销毁时自动 Dispose 所有订阅。
        var charge = LMotion.Create(0f, 1f, 2.35f)
            .WithEase(LitMotion.Ease.InOutCubic)
            .ToObservable();

        // ━━━ 订阅者 1：Target 缩放 ━━━
        // Select 将归一化 t 映射为 Vector3 插值结果；
        // Subscribe 接收最终值并写入 localScale；
        // AddTo(this) 绑定生命周期，防止 this 销毁后继续写入。
        charge.Select(t => Vector3.Lerp(scaleStart, scaleEnd, t))
            .Subscribe(s => target.localScale = s)
            .AddTo(this);

        // ━━━ 订阅者 2：装饰元素圆周运动 ━━━
        // 💡 关键优势：同一 charge 流被复用，无需创建第二个 Tween；
        //   Sin/Cos 组合生成椭圆轨迹，t∈[0,1] 恰好完成一个完整周期；
        //   位移幅度独立于充能进度，体现“时间基线与空间变换解耦”。
        Vector3 accentBase = r3AccentBaseLocalPosition;
        charge.Select(t => accentBase + new Vector3(
                Mathf.Sin(t * Mathf.PI * 2f) * 0.18f,
                Mathf.Cos(t * Mathf.PI * 2f) * 0.1f, 
                0f))
            .Subscribe(p => r3AccentTransform.localPosition = p)
            .AddTo(this);

        // ━━━ 订阅者 3：进度条填充 ━━━
        // 💡 最直接的应用：t 本身即为 fillAmount，无需任何变换；
        //   验证了 ToObservable() 输出的语义正确性（0→1 归一化）。
        charge.Subscribe(t => r3ChargeFill.fillAmount = t)
            .AddTo(this);
        
        // ━━━ 订阅者 4：百分比标签（离散化 + 去重） ━━━
        // FloorToInt(t * 5f) 将连续 t 量化为 0~5 的整数桶；
        // DistinctUntilChanged() 过滤相邻重复值，避免每帧更新 Text；
        // 💡 这是响应式编程的典型模式：派生状态 = 源流 + 变换 + 过滤；
        //   若用传统 Update 或回调，需手动维护 lastBucket 字段并比较。
        charge.Select(t => Mathf.FloorToInt(t * 5f))
            .DistinctUntilChanged()
            .Subscribe(bucket => r3ChargeLabel.text = $"{bucket * 20}%")
            .AddTo(this);
        
        // 💡 总结：四个视觉效果共享同一个 2.35s InOutCubic 时间基线，
        //   但各自拥有独立的变换逻辑、更新频率和生命周期管理；
        //   新增第五个效果只需追加一行 Subscribe，零侵入原有代码。
    }
}