using System;
using ColossalFramework.UI;
using NaturalResourcesBrush.RedirectionFramework.Attributes;

namespace NaturalResourcesBrush.Detours
{
    [TargetType(typeof(BeautificationPanel))]
    public class BeautificationPanelDetour : GeneratedScrollPanel
    {

        private static UIPanel m_OptionsBrushPanel;

        public static void Dispose()
        {
            m_OptionsBrushPanel = null;
        }


        public override ItemClass.Service service
        {
            get { throw new NotImplementedException(); }
        }

        [RedirectMethod]
        protected override void OnButtonClicked(UIComponent comp)
        {
            // Ported from the 1.17 BeautificationPanel.OnButtonClicked (adds the TransportInfo branch).
            object objectUserData = comp.objectUserData;
            BuildingInfo buildingInfo = objectUserData as BuildingInfo;
            NetInfo netInfo = objectUserData as NetInfo;
            TransportInfo transportInfo = objectUserData as TransportInfo;
            TreeInfo treeInfo = objectUserData as TreeInfo;
            PropInfo propInfo = objectUserData as PropInfo;
            //begin mod
            m_OptionsBrushPanel?.Hide();
            //end mod
            if (buildingInfo != null)
            {
                BuildingTool buildingTool = SetTool<BuildingTool>();
                if (buildingTool != null)
                {
                    this.HideAllOptionPanels();
                    buildingTool.m_prefab = buildingInfo;
                    buildingTool.m_relocate = 0;
                }
            }
            if (netInfo != null)
            {
                NetTool netTool = ToolsModifierControl.SetTool<NetTool>();
                if ((Object) netTool != (Object) null)
                {
                    if (netInfo.GetSubService() == ItemClass.SubService.BeautificationParks)
                        this.ShowPathsOptionPanel();
                    else if (netInfo.GetClassLevel() == ItemClass.Level.Level3)
                        this.ShowFloodwallsOptionPanel();
                    else if (netInfo.GetClassLevel() == ItemClass.Level.Level4)
                        this.ShowQuaysOptionPanel();
                    else
                        this.ShowCanalsOptionPanel();
                    netTool.Prefab = netInfo;
                }
            }
            if (transportInfo != null)
            {
                TransportTool transportTool = SetTool<TransportTool>();
                if (transportTool != null)
                {
                    this.HideAllOptionPanels();
                    transportTool.m_prefab = transportInfo;
                    transportTool.m_building = 0;
                }
            }
            if (treeInfo != null)
            {
                var prevTreeTool = GetCurrentTool<TreeTool>();
                TreeTool treeTool = SetTool<TreeTool>();
                if (treeTool != null)
                {
                    this.HideAllOptionPanels();
                    treeTool.m_prefab = treeInfo;
                    treeTool.m_mode = TreeTool.Mode.Single;
                    //begin mod
                    if (prevTreeTool == null)
                    {
                        treeTool.m_brush = toolController.m_brushes[3];
                        treeTool.m_brushSize = 30;
                    }

                    ShowBrushOptionsPanel();
                    //end mod
                }
            }
            if (!(propInfo != null))
                return;
            PropTool propTool = SetTool<PropTool>();
            if (!(propTool != null))
                return;
            this.HideAllOptionPanels();
            propTool.m_prefab = propInfo;
            propTool.m_mode = PropTool.Mode.Single;
            //begin mod
            ShowBrushOptionsPanel();
            //end mod
        }

        private void ShowBrushOptionsPanel()
        {
            if (this.m_OptionsBar != null && m_OptionsBrushPanel == null)
            {
                m_OptionsBrushPanel = this.m_OptionsBar.Find<UIPanel>("BrushPanel");
            }
            if (m_OptionsBrushPanel == null)
            {
                return;
            }
            m_OptionsBrushPanel.zOrder = 1;
            m_OptionsBrushPanel.Show();
        }
    }
}