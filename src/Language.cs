using System;
using System.Collections.Generic;
using System.Windows.Controls;
using Forms=System.Windows.Forms;

namespace LightDrawer {
    // Translate UI resources only. Never pass user-supplied names or paths through this table.
    static class L {
        internal static bool English;
        internal static string T(string zh) {
            if(!English)return zh;
            string value;
            return translations.TryGetValue(zh,out value)?value:zh;
        }
        static readonly Dictionary<string,string> translations=new Dictionary<string,string>{
            {"公共桌面只支持普通快捷方式。","Only standard shortcuts are supported on the Public Desktop."},
            {"未授权，桌面图标保持原样。","Permission was declined. The desktop icon is unchanged."},
            {"Windows 未能更改公共快捷方式的显示状态。","Windows could not change the visibility of this public shortcut."},
            {"系统正在显示受保护的隐藏文件，无法单独收起此图标。","Windows is showing protected files. This icon cannot be hidden individually."},
            {"同名文件已经更换，请先移除旧记录再添加。","A different file now uses this name. Remove the old entry before adding it again."},
            {"部分图标未能恢复，请重新打开轻屉后右键放回桌面。\n","Some icons could not be restored. Reopen LightDrawer and choose Restore to desktop.\n"},
            {"轻屉","LightDrawer"},
            {"轻屉 · 单击展开，右键管理","LightDrawer · Click to open, right-click for settings"},
            {"展开轻屉","Open LightDrawer"},
            {"快捷轮盘","Quick wheel"},
            {"新建分类…","New category…"},
            {"管理分类和外观","Categories and appearance"},
            {"自动隐藏侧边栏","Auto-hide sidebar"},
            {"开机自启","Start at sign-in"},
            {"恢复所有已收纳的桌面图标","Restore all desktop icons"},
            {"退出轻屉","Quit LightDrawer"},
            {" 项\n右键管理分类"," items\nRight-click to manage"},
            {" · 公共桌面只收起 .lnk 和 .url 快捷方式。"," · Only .lnk and .url shortcuts can be hidden on the Public Desktop."},
            {"添加文件或快捷方式","Add files or shortcuts"},
            {"所有文件|*.*","All files|*.*"},
            {"分类与外观","Categories and appearance"},
            {"取消固定","Unpin drawer"},
            {"固定展开","Keep drawer open"},
            {"新建分类","New category"},
            {"快捷轮盘 · 单击鼠标中键","Quick wheel · Middle-click"},
            {"＋  拖入文件或快捷方式","＋  Drop files or shortcuts here"},
            {"单击选文件，也可拖入文件夹","Click to choose files or drop a folder here"},
            {"把常用文件拖到这里","Drop your favorite files here"},
            {"无法打开文件，请检查它是否已移动。\n","Could not open the file. Check whether it has moved.\n"},
            {"未能保存布局。\n","Could not save your layout.\n"},
            {"打开","Open"},
            {"取消轮盘固定","Unpin from wheel"},
            {"固定到快捷轮盘","Pin to wheel"},
            {"在文件夹中显示","Show in folder"},
            {"移到其他分类","Move to category"},
            {"移到首位","Move to first position"},
            {"收起公共桌面图标（需系统确认）","Hide public desktop shortcut (requires approval)"},
            {"收起桌面图标","Hide desktop icon"},
            {"放回桌面","Restore to desktop"},
            {"从抽屉移除（保留原件）","Remove from drawer (keep file)"},
            {"编辑分类 · 名称、图标和颜色…","Edit name, icon and color…"},
            {"分类上移","Move category up"},
            {"分类下移","Move category down"},
            {"删除分类…","Delete category…"},
            {"停靠位置","Sidebar position"},
            {"靠左","Left"},
            {"靠右","Right"},
            {"靠上","Top"},
            {"居中","Center"},
            {"靠下","Bottom"},
            {"抽屉背景","Drawer background"},
            {"清晰底色（遮住桌面图标）","Solid background"},
            {"不透明度 ","Opacity "},
            {"仅点击时展开","Open on click only"},
            {"仅在桌面显示","Show only on desktop"},
            {"使用说明","How to use"},
            {"右键标签可以新建、编辑和排列分类。分类较多时滚动鼠标滚轮查看。 \n\n","Right-click a tab to create, edit or reorder categories. Scroll over the sidebar to see more tabs.\n\n"},
            {"拖入文件、文件夹或快捷方式，单击即可打开。右键可以换分类或移除，原件留在原处。\n\n","Drop files, folders and shortcuts into a drawer. Click to open or right-click to move or remove an entry. Original files stay in place.\n\n"},
            {"桌面文件拖入后会收起。拖回桌面空白处或右键「放回桌面」即可恢复。公共快捷方式可能需要 Windows 确认。\n\n","Desktop icons are hidden when added. Drag them back to the desktop or choose Restore to desktop. Windows may ask for permission for public shortcuts.\n\n"},
            {"单击中键打开轮盘，再按一次收起。也可按住滑向图标后松开启动。右键抽屉项目可固定到轮盘。\n\n","Middle-click to open the wheel. Click again to dismiss, or hold and release over an icon to launch it. Right-click a drawer item to pin it to the wheel.\n\n"},
            {"单击图钉保持展开。右下角托盘图标可重新呼出轻屉。","Pin a drawer to keep it open. Click the tray icon to show LightDrawer."},
            {"删除「","Delete “"},
            {"」和其中 ","” and its "},
            {" 条收纳记录？原文件和快捷方式会保留。"," entries? Original files and shortcuts will be kept."},
            {"\n删除最后一个分类后会创建一个空抽屉。","\nAn empty drawer will replace the last category."},
            {"删除分类","Delete category"},
            {"游戏娱乐","Games"},
            {"开发工具","Development"},
            {"常用文件","Files"},
            {"社交沟通","Social"},
            {"我的抽屉","My drawer"},
            {"分类数据不完整，已保留原配置。","The category data is incomplete. Your original settings have been preserved."},
            {"轻屉无法继续运行。\n","LightDrawer could not continue.\n"},
            {"以下项目的桌面显示未改变：\n","Desktop visibility did not change for these items.\n"},
            {"\n按住拖回桌面空白处，或拖到另一分类","\nDrag to the desktop or another category"},
            {"放到桌面空白处恢复图标","Drop on desktop to restore"},
            {"移至「","Move to “"},
            {"松开放回桌面","Release to restore"},
            {"拖到桌面空白处，Esc 取消","Drop on desktop · Esc to cancel"},
            {"没有移除收纳记录，恢复桌面图标失败。\n","Could not restore the icon. The entry was kept.\n"},
            {"未删除分类，有项目无法放回桌面。\n","Could not restore all icons. The category was kept.\n"},
            {"框选后贴在屏幕上","Drag to pin a screen region"},
            {"点击窗口置顶或取消置顶","Click a window to toggle pinning"},
            {"   ·   Esc 取消","   ·   Esc to cancel"},
            {"请拖动框选更大的区域   ·   Esc 取消","Select a larger area   ·   Esc to cancel"},
            {"   ·   单击复制   ·   Esc 取消","   ·   Click to copy   ·   Esc to cancel"},
            {"   ·   松开贴图","   ·   Release to pin"},
            {"已置顶 · 再选一次取消","Pinned · Repeat to unpin"},
            {"已取消置顶","Window unpinned"},
            {"已复制  ","Copied  "},
            {"无法更改开机自启。\n","Could not update startup settings.\n"},
            {"找不到当前用户的启动文件夹。","Your Startup folder was not found."},
            {"启动文件夹有同名的其他快捷方式，已保留原文件。","A different shortcut with this name already exists in Startup. It was left unchanged."},
            {"未能保存启动快捷方式。","Could not save the startup shortcut."},
            {"登录 Windows 时启动轻屉","Launch LightDrawer at sign-in"},
            {"游戏","Games"},
            {"代码","Code"},
            {"文件夹","Folder"},
            {"聊天","Chat"},
            {"收藏","Favorites"},
            {"音乐","Music"},
            {"相册","Pictures"},
            {"工作","Work"},
            {"阅读","Reading"},
            {"喜欢","Likes"},
            {"网络","Web"},
            {"收纳","Storage"},
            {"编辑分类","Edit category"},
            {"输入分类名称","Enter a category name"},
            {"分类图标","Category icon"},
            {"标签颜色","Tab color"},
            {"取消","Cancel"},
            {"创建分类","Create category"},
            {"保存修改","Save changes"},
            {"请填写分类名称","Enter a category name"},
            {"这个分类名已经用过了","This category name is already in use"},
            {"轻屉 · ","LightDrawer · "},
            {"关闭","Close"},
            {"轮盘小工具","Wheel tools"},
            {"勾选工具，用上下箭头调整顺时针顺序","Select tools and use the arrows to reorder them."},
            {"保存设置","Save changes"},
            {"恢复默认","Reset defaults"},
            {"至少选 1 个","Select at least one"},
            {"上移","Move up"},
            {"下移","Move down"},
            {"剪贴板历史","Clipboard history"},
            {"轻屉 · 贴图","LightDrawer · Screen pin"},
            {"复制图片    Ctrl+C","Copy image    Ctrl+C"},
            {"关闭贴图    双击","Close    Double-click"},
            {"复制图片失败","Could not copy image"},
            {"倒计时","Timer"},
            {" 分    "," min    "},
            {" 秒"," sec"},
            {"开始","Start"},
            {"重置","Reset"},
            {"继续","Resume"},
            {"请输入有效时长，秒数为 0 到 59。","Enter a valid duration. Seconds must be between 0 and 59."},
            {"暂停","Pause"},
            {"时间到","Time’s up"},
            {"未能启用中键。仍可点击抽屉标题栏的圆形按钮打开轮盘。","Middle-click is unavailable. Use the wheel button in the drawer header."},
            {"轮盘的 8 个位置都已固定。右键一个轮盘图标取消固定后，再添加新项目。","All 8 slots are pinned. Right-click an icon on the wheel to unpin it first."},
            {"已固定 8 项，请右键选中需要替换的位置。","All 8 slots are full. Right-click a slot to replace it."},
            {"文件或快捷方式|*.*","Files or shortcuts|*.*"},
            {"打开轮盘","Open wheel"},
            {"添加固定项目…","Pin an item…"},
            {"选择和排列小工具…","Choose and arrange tools…"},
            {"单击中键 · 非全屏窗口","Middle-click outside full-screen apps"},
            {"单击中键 · 仅桌面和轻屉","Middle-click on desktop and LightDrawer only"},
            {"仅通过按钮打开","Button only"},
            {"自动推荐到空位","Suggest items for empty slots"},
            {"开启后只在本机统计通过轻屉打开各项的次数，用于推荐到空位。关闭后清除计数。","LightDrawer will count launches locally to suggest items for empty slots. Turn this off to clear the counts."},
            {"自动推荐","Suggestions"},
            {"取色器","Color picker"},
            {"贴图","Screen pin"},
            {"系统设置","Settings"},
            {"截图","Screenshot"},
            {"计算器","Calculator"},
            {"记事本","Notepad"},
            {"任务管理器","Task Manager"},
            {"剪贴板","Clipboard"},
            {"窗口置顶","Pin window"},
            {"无法打开","Could not open "},
            {"。请检查 Windows 中的相关应用。\n",". Check that the Windows app is installed.\n"},
            {"轻屉 · 快捷轮盘","LightDrawer · Quick wheel"},
            {"固定在此位置","Pin here"},
            {"移动或交换位置","Move or swap"},
            {"上","Top"},
            {"右上","Top right"},
            {"右","Right"},
            {"右下","Bottom right"},
            {"下","Bottom"},
            {"左下","Bottom left"},
            {"左","Left"},
            {"左上","Top left"},
            {"移出轮盘","Remove from wheel"},
            {"移除此推荐","Dismiss suggestion"},
            {"从抽屉选择","Choose from drawers"},
            {"浏览文件或快捷方式…","Browse for a file or shortcut…"},
            {"选择文件替换…","Replace with file…"},
            {"位置 ","Slot "},
            {"小工具","Tools"},
            {"松开中键使用","Release to use"},
            {"单击使用","Click to use"},
            {"右键自选工具","Right-click to edit"},
            {"添加收藏","Pin an item"},
            {"单击选择项目","Click to choose"},
            {"松开中键打开","Release to open"},
            {"已固定 · 右键管理","Pinned · Right-click"},
            {"推荐 · 右键固定","Suggested · Pin"},
            {"滑向图标后松开","Slide and release"},
            {"点 ＋ 添加项目","Click + to add"},
            {"右键管理 · 点此关闭","Click to close"},
            {"请松开组合键，或按 Win + V 打开。","Release the modifier keys or press Win + V."},
            {"系统未接受快捷键，请按 Win + V 打开。","Windows did not accept the shortcut. Press Win + V."},
            {"请点击需要置顶的应用窗口。","Select an application window to pin."},
            {"目标应用不允许改变置顶状态。","The selected app does not allow pinning."},
        };
    }

    sealed partial class Drawer {
        const string LanguageTitle="语言 / Language";
        internal void SetLanguage(bool english) {
            if(closed || L.English==english)return;
            model.Language=english?"en":"zh-CN";
            L.English=english;
            FontFamily=UI.InterfaceFont();
            foreach(System.Windows.Window w in System.Windows.Application.Current.Windows) {
                var timer=w as Countdown;
                if(timer!=null)timer.Localize();
                var sticker=w as Sticker;
                if(sticker!=null)sticker.Localize();
            }
            Save();
            if(wheel!=null)wheel.Close();
            BuildTabs();
            if(active!=null)Fill();
            if(!preview)Dispatcher.BeginInvoke(new Action(()=>{if(!closed)UpdateTrayMenu();}));
            grace=10;
        }
        internal MenuItem LanguageMenu() {
            var languages=UI.Option(LanguageTitle,null);
            languages.Items.Add(UI.Option("简体中文",()=>SetLanguage(false),!L.English));
            languages.Items.Add(UI.Option("English",()=>SetLanguage(true),L.English));
            return languages;
        }
        internal Forms.ToolStripMenuItem TrayLanguages() {
            var languages=new Forms.ToolStripMenuItem(LanguageTitle);
            languages.DropDownItems.Add(new Forms.ToolStripMenuItem("简体中文",null,(s,e)=>SetLanguage(false)){Checked=!L.English});
            languages.DropDownItems.Add(new Forms.ToolStripMenuItem("English",null,(s,e)=>SetLanguage(true)){Checked=L.English});
            return languages;
        }
    }
}
