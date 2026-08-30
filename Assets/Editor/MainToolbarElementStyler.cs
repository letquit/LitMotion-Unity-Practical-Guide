using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;
using UnityUtils; // 💡 项目自定义命名空间，可能包含扩展方法或常量

/// <summary>
/// 工具栏元素样式注入器：为非侵入式 UI 定制提供统一入口。
/// 
/// 💡 存在意义：
///   [MainToolbarElement] 创建的控件无公开 class name 或 selector，
///   标准 USS 无法精准定位；此工具类通过运行时 DOM 查询+内联样式注入，
///   弥补声明式 API 在样式控制上的缺口，同时避免修改 Unity 内置资源。
/// </summary>
public static class MainToolbarElementStyler
{
    /// <summary>
    /// 泛型样式注入方法：按名称定位元素并应用类型安全的样式操作。
    /// 
    /// 💡 delayCall 的必要性：
    ///   工具栏元素在 EditorApplication.update 之后才完成挂载与命名，
    ///   同步调用 FindElementByName 大概率返回 null；
    ///   delayCall 将执行推迟到当前帧末尾的"延迟调用阶段"，
    ///   此时 UI 树已稳定，元素可被可靠查询。
    ///   
    /// 💡 泛型约束 where T : VisualElement 确保编译期类型安全，
    ///    避免传入非 UI 类型导致运行时异常；
    ///    Action<T> 回调接收强类型参数，调用方无需手动 cast。
    /// </summary>
    public static void StyleElement<T>(string elementName, System.Action<T> styleAction) where T : VisualElement
    {
        EditorApplication.delayCall += () =>
        {
            ApplyStyle(elementName, (element) =>
            {
                T targetElement = null;

                // 💡 优先尝试直接类型转换：
                //   若 FindElementByName 返回的元素本身就是 T 类型，
                //   直接使用，避免不必要的子树遍历开销
                if (element is T typedElement)
                {
                    targetElement = typedElement;
                }
                else
                {
                    // 💡 回退至子树查询：
                    //   当目标元素是复合控件的内部子节点时（如 Slider 内的 Image），
                    //   外层容器类型不匹配 T，需在其后代中搜索首个 T 实例；
                    //   Query<T>().First() 是深度优先搜索，性能优于全量 ToList()
                    targetElement = element.Query<T>().First();
                }

                // 💡 null 检查防止查询失败导致的 NullReferenceException；
                //   静默失败是有意设计：工具栏元素可能因用户配置/版本差异不存在，
                //   样式注入不应阻断编辑器正常启动
                if (targetElement != null)
                {
                    styleAction(targetElement);
                }
            });
        };
    }

    /// <summary>
    /// 样式应用中间层：解耦查找逻辑与样式操作。
    /// 
    /// 💡 单独抽取此方法使 StyleElement 的泛型逻辑更清晰，
    ///    同时为未来扩展（如缓存、重试机制）预留接入点；
    ///    Action<VisualElement> 使用基类签名，兼容任意子类型回调。
    /// </summary>
    private static void ApplyStyle(string elementName, System.Action<VisualElement> styleCallback)
    {
        var element = FindElementByName(elementName);
        if (element != null)
        {
            styleCallback(element);
        }
    }
    
    /// <summary>
    /// 元素查找核心：双重策略确保跨版本兼容性。
    /// 
    /// 💡 Resources.FindObjectsOfTypeAll<EditorWindow> 获取所有打开的编辑器窗口，
    ///    包括主编辑器窗口、Project Settings、Inspector 等；
    ///    工具栏仅存在于主编辑器窗口，但遍历全部窗口是防御性设计，
    ///    避免因窗口类型变更导致查找失效。
    ///    
    /// 💡 双重查找策略：
    ///   1. root.Q<VisualElement>(name)：按 VisualElement.name 属性精确匹配，
    ///      这是 UI Toolkit 的标准标识机制，优先级最高；
    ///   2. tooltip 回退：某些 Unity 版本未给工具栏元素设置 name，
    ///      但 tooltip 始终与 [MainToolbarElement] 路径一致，
    ///      作为备选标识符保证向后兼容。
    ///      
    /// 💡 返回 null 而非抛异常：
    ///    编辑器扩展必须容忍 UI 结构的不确定性，
    ///    调用方已通过 null 检查处理缺失情况。
    /// </summary>
    private static VisualElement FindElementByName(string name)
    {
        var windows = Resources.FindObjectsOfTypeAll<EditorWindow>();
        foreach (var window in windows)
        {
            var root = window.rootVisualElement;
            if (root == null) continue; // 💡 跳过未初始化完成的窗口

            // 💡 策略一：按 name 属性查找
            var element = root.Q<VisualElement>(name);
            if (element != null) return element;

            // 💡 策略二：按 tooltip 属性查找
            //   Where + First 组合实现条件过滤+短路返回，
            //   比 ToList().FirstOrDefault() 更高效（惰性求值）
            element = root.Query<VisualElement>()
                .Where(e => e.tooltip == name)
                .First();
            if (element != null) return element;
        }
        return null;
    }
}