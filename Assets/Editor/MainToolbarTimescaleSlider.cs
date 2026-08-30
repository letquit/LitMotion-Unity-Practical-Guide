using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 主工具栏时间缩放滑块：演示 MainToolbarSlider 控件的完整用法。
/// 
/// 💡 与 ResetTimeScaleButton 的协作关系：
///   二者通过共享路径 "Timescale/Slider" 和全局 Time.timeScale 状态联动，
///   按钮点击 → 修改 timeScale → Refresh → 滑块重读值；
///   滑块拖动 → OnSliderValueChanged → 修改 timeScale；
///   形成无直接引用的双向同步闭环。
/// </summary>
public class MainToolbarTimescaleSlider
{
    // 💡 常量提取避免魔法数字，k_ 前缀是 Unity 源码风格约定；
    //    值域 [0,5] 覆盖暂停到 5 倍速的常用调试区间，
    //    k_padding 预留样式调整空间，但实际未使用（见下方 Styler）
    private const float k_minTimeScale = 0f;
    private const float k_maxTimeScale = 5f;
    private const float k_padding = 10f;

    /// <summary>
    /// 时间缩放滑块元素工厂。
    /// 
    /// 💡 MainToolbarSlider 构造器参数语义：
    ///   context: 显示标签与 tooltip
    ///   initialValue: 初始值（仅首次创建时生效，后续由 Refresh 驱动更新）
    ///   min/max: 滑块拖拽范围边界
    ///   callback: 用户拖动释放或点击轨道时的值变更通知
    ///   
    /// 💡 注意：initialValue 不是绑定！
    ///   它仅在元素首次实例化时设置 UI 初始状态，
    ///   之后 UI 与 Time.timeScale 的同步完全依赖
    ///   MainToolbar.Refresh + 内部重读机制，非实时监听。
    /// </summary>
    [MainToolbarElement("Timescale/Slider", defaultDockPosition = MainToolbarDockPosition.Middle)]
    public static MainToolbarElement TimeSlider()
    {
        // 💡 MainToolbarContent 双参数重载：
        //   第一参数为工具栏内显示的简短标签，
        //   第二参数为鼠标悬停时的完整 tooltip；
        //   当工具栏空间不足时，标签自动隐藏仅保留滑块轨道
        var context = new MainToolbarContent("Time Scale", "Time Scale");

        // 💡 MainToolbarSlider 是专为工具栏设计的轻量滑块，
        //    相比 UI Toolkit 原生 Slider 去除了输入框、刻度等冗余元素，
        //    高度压缩以适应工具栏 20px 行高约束
        var slider = new MainToolbarSlider(
            context, 
            Time.timeScale,      // 💡 初始值快照，非持续绑定
            k_minTimeScale, 
            k_maxTimeScale, 
            OnSliderValueChanged // 💡 值变更回调，用户交互触发
        );

        // 💡 populateContextMenu 是工具栏元素的统一右键菜单扩展点，
        //    委托签名接收 GenericMenu，支持多级子菜单与分隔符；
        //    此处添加 "Reset" 动作，点击后将 timeScale 归一并刷新自身，
        //    提供比拖动回 1.0 更精确快捷的重置方式
        slider.populateContextMenu = (menu) =>
        {
            menu.AppendAction("Reset", _ =>
            {
                Time.timeScale = 1f;
                // 💡 自刷新：修改全局状态后通知自身重读，
                //    确保 UI 值与 Time.timeScale 严格一致；
                //    即使当前值已是 1f，Refresh 仍会触发重绘，
                //    保证视觉反馈的确定性
                MainToolbar.Refresh("Timescale/Slider");
            });
        };

        // 💡 样式注入仅针对 VisualElement 基类，
        //    因 MainToolbarSlider 内部结构未暴露具体子类型，
        //    使用基类可安全访问外层容器样式属性；
        //    paddingLeft=10 在滑块左侧创建呼吸空间，
        //    避免与相邻按钮图标视觉粘连
        MainToolbarElementStyler.StyleElement<VisualElement>("Timescale/Slider", (element) =>
        {
            element.style.paddingLeft = 10f;
        });
        
        return slider;
    }

    /// <summary>
    /// 滑块值变更回调：将用户输入写入全局时间缩放。
    /// 
    /// 💡 此方法仅在用户主动交互时调用，
    ///    程序化修改 Time.timeScale 不会触发此回调，
    ///    避免了“UI→State→UI”的无限循环风险。
    /// 💡 无需手动 Clamp，MainToolbarSlider 内部已限制输出范围。
    /// </summary>
    private static void OnSliderValueChanged(float newValue)
    {
        Time.timeScale = newValue;
    }
}