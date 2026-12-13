using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using ICities;
using UnityEngine;

namespace CarBanPolicy
{
    /// <summary>把原本堆在一个滚动页中的设置按分类拆成顶部标签页。
    /// 使用游戏原生 UITabstrip/UITabContainer，每页由 UIHelper 构建原有控件。</summary>
    internal sealed class SettingsTabs
    {
        private readonly UIHelperBase m_fallback;
        private readonly List<UIComponent> m_pages = new List<UIComponent>();
        private readonly List<UIButton> m_tabs = new List<UIButton>();
        private UITabstrip m_strip;
        private UITabContainer m_container;
        private int m_current;

        internal SettingsTabs(UIHelperBase helper, string[] names)
        {
            m_fallback = helper;
            try
            {
                UIComponent root = FindRootComponent(helper);
                if (root == null || names == null || names.Length == 0) return;
                Build(root, names);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CarBanPolicy] 顶部标签初始化失败，回退普通设置页: " + e.Message);
                m_strip = null;
                m_container = null;
                m_pages.Clear();
                m_tabs.Clear();
            }
        }

        internal bool Available
        {
            get { return m_strip != null && m_container != null && m_pages.Count > 0; }
        }

        internal UIHelperBase Page(int index)
        {
            if (!Available || index < 0 || index >= m_pages.Count) return m_fallback;
            return new UIHelper(m_pages[index]);
        }

        private void Build(UIComponent root, string[] names)
        {
            float width = Mathf.Max(560f, root.width - 24f);
            m_strip = root.AddUIComponent<UITabstrip>();
            m_strip.name = "CarBanPolicyTabs";
            m_strip.relativePosition = new Vector3(8f, 8f);
            m_strip.width = width;
            m_strip.height = 34f;
            m_strip.autoSize = false;
            m_strip.clipChildren = true;

            m_container = root.AddUIComponent<UITabContainer>();
            m_container.name = "CarBanPolicyTabPages";
            m_container.relativePosition = new Vector3(8f, 46f);
            m_container.width = width;
            m_container.height = Mathf.Max(420f, root.height - 56f);
            m_container.autoSize = false;
            m_container.clipChildren = true;

            float tabWidth = width / names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                UIButton tab = m_strip.AddTab(names[i]);
                tab.width = tabWidth;
                tab.height = 30f;
                tab.autoSize = false;
                tab.textScale = names.Length > 7 ? 0.72f : 0.85f;
                tab.tooltip = names[i];
                m_tabs.Add(tab);

                UIPanel tabPage = m_container.AddTabPage(names[i]) as UIPanel;
                if (tabPage == null) throw new Exception("AddTabPage 返回空页面");
                tabPage.autoSize = false;
                tabPage.width = width;
                tabPage.height = m_container.height;
                tabPage.relativePosition = Vector3.zero;
                UIScrollablePanel page = tabPage.AddUIComponent<UIScrollablePanel>();
                page.width = width - 8f;
                page.height = m_container.height - 8f;
                page.autoLayout = true;
                page.autoLayoutDirection = LayoutDirection.Vertical;
                page.autoLayoutStart = LayoutStart.TopLeft;
                page.autoLayoutPadding = new RectOffset(2, 2, 2, 8);
                page.autoSize = false;
                page.clipChildren = true;
                page.freeScroll = false;
                page.scrollWheelDirection = UIOrientation.Vertical;
                page.scrollWheelAmount = 40;
                page.scrollWithArrowKeys = true;
                page.relativePosition = new Vector3(0f, 0f);
                m_pages.Add(page);
            }

            m_strip.tabPages = m_container;
            m_container.tabIndex = 0;
            m_strip.selectedIndex = 0;
            m_container.selectedIndex = 0;
            m_strip.eventSelectedIndexChanged += OnTabChanged;
            Select(0);
            Debug.Log("[CarBanPolicy] 顶部设置标签已创建：" + names.Length + " 页。");
        }

        private void OnTabChanged(UIComponent component, int index)
        {
            Select(index);
        }

        private void Select(int index)
        {
            m_current = index;
            for (int i = 0; i < m_pages.Count; i++)
            {
                m_pages[i].isVisible = i == index;
            }
            if (m_container != null) m_container.selectedIndex = index;
        }

        private static UIComponent FindRootComponent(UIHelperBase helper)
        {
            if (helper == null) return null;
            Type type = helper.GetType();
            if (type.FullName == "ColossalFramework.UI.UIHelper")
            {
                System.Reflection.FieldInfo field = type.GetField("m_Root",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.NonPublic);
                if (field != null) return field.GetValue(helper) as UIComponent;
            }
            return null;
        }
    }
}
