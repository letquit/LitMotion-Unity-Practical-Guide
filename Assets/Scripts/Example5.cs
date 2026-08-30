using LitMotion;
using LitMotion.Extensions; // 💡 提供 BindToPositionX/Y/Z 等语义化绑定扩展
using PrimeTween;            // 💡 仅用于语法对照，非运行时依赖
using UnityEngine;

/// <summary>
/// LitMotion Sequence 编排示例：演示 Append/Join/Insert 三种时间线组合模式。
/// 
/// 💡 教学定位：
///   展示 LSequence 作为“纯时间容器”的值驱动本质；
///   通过 PrimeTween 对照，揭示“动作编排 vs 目标编排”的架构差异；
///   所有操作均为结构体链式调用，全程零 GC 分配。
/// </summary>
public class Example5 : MonoBehaviour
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
        // 💡 LSequence.Create() 创建空的时间线容器（结构体）
        //   后续 Append/Join/Insert 返回新配置结构体，原对象不可变；
        //   Run() 触发实际调度，返回 MotionHandle 用于生命周期管理。
        LSequence.Create()
            // 💡 Append：串行追加，新动作在前一动作结束后开始
            //   X 轴位移 1f，耗时 1s，从当前位置出发；
            //   BindToPositionX 返回 MotionAction<float>，作为序列元素被调度。
            .Append(LMotion.Create(target.position.x, target.position.x + 1f, 1f)
                .BindToPositionX(target))
            
            // 💡 Join：并行叠加，新动作与前一动作同时开始
            //   Y 轴位移 0.5f，耗时 1s，与 X 轴动画同步执行；
            //   Join 不改变时间线终点，仅增加并发层；
            //   注意：Join 的元素时长若超过当前序列长度，会自动扩展总时长。
            .Join(LMotion.Create(target.position.y, target.position.y + 0.5f, 1f)
                .BindToPositionY(target))
            
            // 💡 Insert：绝对时间插入，在指定时刻强制启动动作
            //   Z 轴位移 -0.75f，耗时 1.15s，从 t=0 时刻开始；
            //   与 Append/Join 的相对时序不同，Insert 锚定全局时间点；
            //   常用于“延迟触发”“对齐节拍”“覆盖默认行为”等精确控制场景。
            .Insert(0f, LMotion.Create(target.localPosition.z, target.position.z - 0.75f, 1.15f)
                .BindToPositionZ(target))
            
            // 💡 Run()：编译并启动序列，返回 MotionHandle
            //   此时才真正注册到 LitMotion 调度器，此前仅为配置构建；
            //   返回的 handle 支持 Cancel/Pause/Resume/Complete 等运行时控制。
            .Run()
            .AddTo(target); // 💡 生命周期绑定：target 销毁时自动取消整个序列
        
        // 💡 PrimeTween 功能等价写法对照：
        //   Sequence.Create()
        //       .Chain(Tween.PositionX(target, endValue: target.position.x + 1f, duration: 0.4f))
        //       .Group(Tween.PositionY(target, endValue: target.position.y + 0.5f, duration: 0.4f))
        //       .Insert(atTime: 0f, Tween.PositionZ(target, endValue: target.position.z - 0.75f, duration: 0.5f));
        //
        // 💡 范式差异深度解析：
        //   PrimeTween 的 Sequence 是“目标感知”的：
        //     - Chain/Group/Insert 的参数直接包含 target 和属性路径；
        //     - 序列与具体 Transform 强耦合，无法脱离目标独立存在；
        //     - 难以实现“同一编排模板应用于多个异构对象”。
        //   
        //   LitMotion 的 LSequence 是“目标无关”的：
        //     - Append/Join/Insert 接收的是已绑定的 MotionAction（即 Tween + Bind 的组合结果）；
        //     - 序列仅负责时间调度，不关心动作内容或目标类型；
        //     - 可将 LSequence 配置存储为字段/静态变量，运行时动态注入不同 target；
        //     - 天然支持 R3/UniTask 集成：序列可作为 IObservable 或 awaitable 使用。
        //   
        // 💡 为何 LitMotion 要求先 Bind 再传入 Sequence？
        //   这是 Value-Based Design 的必然结果：Tween<float> 本身无副作用，
        //   只有 Bind 后才成为可调度的“动作单元”；
        //   Sequence 操作的是动作单元，而非原始 Tween 或目标对象；
        //   这种分层使序列具备正交组合能力——同一 Tween 可被多个序列复用，
        //   同一序列可包含来自不同源的动作（如 LitMotion + 自定义 IAction）。
    }
}