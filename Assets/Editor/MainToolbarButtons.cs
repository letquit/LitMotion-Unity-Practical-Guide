using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 主工具栏按钮集合：通过声明式特性注册编辑器工具栏元素。
/// 
/// 💡 核心范式转变：
///   旧版 EditorToolbar 需手动 new Button() + Add() + 管理生命周期；
///   新版 MainToolbarElement 仅需标记静态方法，Unity 自动完成：
///   - 元素发现与实例化
///   - 布局位置分配（defaultDockPosition）
///   - 序列化持久化（用户拖拽重排后保持位置）
///   开发者只需关注"元素是什么"和"点击做什么"。
/// </summary>
public class MainToolbarButtons
{
    /// <summary>
    /// 项目设置按钮：最简工具栏元素模板。
    /// 
    /// 💡 [MainToolbarElement] 路径约定：
    ///   "Project/Open Project Settings" 采用斜杠分隔的层级路径，
    ///   Unity 据此在工具栏溢出菜单中组织分组；
    ///   defaultDockPosition = Middle 指定初始停靠区域，
    ///   用户可后续拖拽覆盖，但首次加载时以此为基准。
    ///   
    /// 💡 静态工厂方法签名要求：
    ///   必须返回 MainToolbarElement（或其子类），无参数；
    ///   Unity 在编辑器启动时反射调用此方法一次，
    ///   返回的对象被缓存复用，非每帧重建。
    /// </summary>
    [MainToolbarElement("Project/Open Project Settings", defaultDockPosition = MainToolbarDockPosition.Middle)]
    public static MainToolbarElement ProjectSettingsButton()
    {
        // 💡 EditorGUIUtility.IconContent 加载编辑器内置图标，
        //    "SettingsIcon" 是 Unity 预定义的图标名称，
        //    自动适配深色/浅色主题与高DPI缩放；
        //    .image as Texture2D 安全转换，避免 null 引用
        var icon = EditorGUIUtility.IconContent("SettingsIcon").image as Texture2D;

        // 💡 MainToolbarContent 封装按钮的视觉内容（图标+可选文本），
        //    与行为逻辑分离，支持未来扩展 tooltip、badge 等元数据
        var context = new MainToolbarContent(icon);

        // 💡 MainToolbarButton 构造器接收 content + Action 回调，
        //    点击时执行 SettingsService.OpenProjectSettings()，
        //    该 API 是打开项目设置窗口的官方推荐方式，
        //    比 EditorWindow.GetWindow 更稳定且支持搜索定位
        return new MainToolbarButton(context, () => { SettingsService.OpenProjectSettings(); });
    }

    /// <summary>
    /// 时间缩放重置按钮：演示跨元素联动与样式定制。
    /// 
    /// 💡 元素间通信机制：
    ///   MainToolbar.Refresh("Timescale/Slider") 通知指定路径的元素
    ///   重新读取数据源（此处为 Time.timeScale），实现按钮→滑块的单向同步；
    ///   这种"发布-订阅"模式避免了元素间的直接引用耦合，
    ///   各元素仅通过字符串路径标识彼此，支持动态增删。
    ///   
    /// 💡 样式定制的必要性：
    ///   默认工具栏按钮尺寸对紧凑布局过大，
    ///   MainToolbarElementStyler 提供非侵入式的样式注入点，
    ///   无需修改 USS 文件或创建自定义 VisualElement 子类。
    /// </summary>
    [MainToolbarElement("Timescale/Reset", defaultDockPosition = MainToolbarDockPosition.Middle)]
    public static MainToolbarElement ResetTimeScaleButton()
    {
        var icon = EditorGUIUtility.IconContent("Refresh").image as Texture2D;

        // 💡 第二参数 "Reset" 为按钮文本标签，
        //    当工具栏空间充足时显示文字+图标，空间不足时仅显示图标，
        //    Unity 自动处理响应式可见性切换
        var context = new MainToolbarContent(icon, "Reset");

        var button = new MainToolbarButton(context, () =>
        {
            // 💡 直接修改全局 Time.timeScale，
            //    影响所有 MonoBehaviour.Update / FixedUpdate 的时间步长；
            //    注意：此操作立即生效，无需 EditorApplication.Step()
            Time.timeScale = 1f;

            // 💡 刷新同组滑块元素，使其 UI 值同步更新；
            //    路径 "Timescale/Slider" 必须与对应元素的
            //    [MainToolbarElement] 路径完全匹配（大小写敏感）
            MainToolbar.Refresh("Timescale/Slider");
        });
        
        // 💡 MainToolbarElementStyler.StyleElement 按类型+路径精准定位元素，
        //    泛型参数 EditorToolbarButton 限定目标类型，
        //    字符串路径 "Timescale/Reset" 进一步缩小范围（注：此处拼写应为 Timescale）；
        //    回调在元素每次被添加到工具栏时执行，支持热重载样式调整
        MainToolbarElementStyler.StyleElement<UnityEditor.Toolbars.EditorToolbarButton>("Timescale/Reset", element =>
        {
            // 💡 移除默认内边距与外边距，使按钮紧凑贴合相邻元素；
            //    UI Toolkit 样式属性均为 StyleLength 类型，
            //    赋值 float 时隐式转换为像素单位
            element.style.paddingLeft = 0f;
            element.style.paddingRight = 0f;
            element.style.marginLeft = 0f;
            element.style.marginRight = 0f;

            // 💡 固定宽度确保按钮在不同 DPI/主题下尺寸一致，
            //    minWidth/maxWidth 同时设置等效于 width: 20px，
            //    避免 flex 布局导致的意外拉伸
            element.style.minWidth = 20f;
            element.style.maxWidth = 20f;

            // 💡 Q<Image>() 查询子元素中的图标节点，
            //    Image 是 UI Toolkit 内置的纹理显示控件；
            //    调整其尺寸为 12x12 以匹配紧凑按钮容器，
            //    null 检查防止元素结构变更导致的运行时错误
            var image = element.Q<Image>();
            if (image != null)
            {
                image.style.width = 12f;
                image.style.height = 12f;
            }
        });

        return button;
    }
}