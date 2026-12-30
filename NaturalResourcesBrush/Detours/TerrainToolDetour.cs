using System;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework;
using NaturalResourcesBrush.OptionsFramework;
using NaturalResourcesBrush.RedirectionFramework.Attributes;
using UnityEngine;

namespace NaturalResourcesBrush.Detours
{
    [TargetType(typeof(TerrainTool))]
    public class TerrainToolDetour : TerrainTool
    {
        private static SavedInputKey m_UndoKey;
        private static Vector3 m_mousePosition;
        internal static Vector3 m_startPosition;
        private static Vector3 m_endPosition;
        private static Ray m_mouseRay;
        private static float m_mouseRayLength;
        private static bool m_mouseLeftDown;
        private static bool m_mouseRightDown;
        private static bool m_mouseRayValid;
        private static bool m_strokeEnded;
        private static int m_strokeXmin;
        private static int m_strokeXmax;
        private static int m_strokeZmin;
        private static int m_strokeZmax;
        private static int m_undoBufferFreePointer;

        private static List<UndoStroke> m_undoListArray = null;
        private static List<UndoStroke> m_undoList => m_undoListArray ?? (m_undoListArray = new List<UndoStroke>());
        private static bool m_strokeInProgress;
        private static bool m_undoRequest;

        public static bool isDitch = false;
        private static ushort[] ditchHeights;
        private static ushort[] m_tempBuffer;
        public static SizeMode m_sizeMode;

        public static void Dispose()
        {
            m_UndoKey = null;
            m_sizeMode = SizeMode.Single;
        }


        [RedirectMethod]
        public new bool IsUndoAvailable()
        {
            if (m_undoList != null)
                return m_undoList.Count > 0;
            return false;
        }

        [RedirectMethod]
        public static void Undo(TerrainTool tool)
        {
            m_undoRequest = true;
        }

        [RedirectMethod]
        public new void ResetUndoBuffer()
        {
            m_undoList.Clear();
            ushort[] backupHeights = Singleton<TerrainManager>.instance.BackupHeights;
            ushort[] rawHeights = Singleton<TerrainManager>.instance.RawHeights;
            for (int index1 = 0; index1 <= 1080; ++index1)
            {
                for (int index2 = 0; index2 <= 1080; ++index2)
                {
                    int index3 = index1 * 1081 + index2;
                    backupHeights[index3] = rawHeights[index3];
                }
            }
        }

        [RedirectMethod]
        protected override void Awake()
        {
            BaseAwake();
            //begin mod
            //end mod
            if (!Singleton<LoadingManager>.exists)
                return;
            Singleton<LoadingManager>.instance.m_levelLoaded += new LoadingManager.LevelLoadedHandler(OnLevelLoaded);
        }

        [RedirectReverse]
        private void OnLevelLoaded(SimulationManager.UpdateMode mode)
        {
            UnityEngine.Debug.Log("Lalala");
        }

        protected void BaseAwake()
        {
            m_toolController = GetComponent<ToolController>();
        }

        [RedirectMethod]
        protected override void OnToolGUI(UnityEngine.Event e)
        {
            if (!m_toolController.IsInsideUI && e.type == UnityEngine.EventType.MouseDown)
            {
                if (e.button == 0)
                {
                    m_mouseLeftDown = true;
                    m_endPosition = m_mousePosition;
                }
                else if (e.button == 1)
                {
                    //begin mod
                    if (m_mode == TerrainTool.Mode.Shift || m_mode == TerrainTool.Mode.Soften || isDitch)
                        //end mod
                        m_mouseRightDown = true;
                    else if (m_mode == TerrainTool.Mode.Level || m_mode == TerrainTool.Mode.Slope)
                    {
                        m_startPosition = m_mousePosition;
                    }
                }
            }
            else if (e.type == UnityEngine.EventType.MouseUp)
            {
                if (e.button == 0)
                {
                    m_mouseLeftDown = false;
                    if (!m_mouseRightDown)
                        m_strokeEnded = true;
                }
                else if (e.button == 1)
                {
                    m_mouseRightDown = false;
                    if (!m_mouseLeftDown)
                        m_strokeEnded = true;
                }
            }
            if (m_UndoKey == null)
            {
                m_UndoKey = (SavedInputKey)typeof(TerrainTool).GetField("m_UndoKey", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(this);
            }

            if (!m_UndoKey.IsPressed(e) || m_undoRequest || (m_mouseLeftDown || m_mouseRightDown) || !IsUndoAvailable())
                return;
            Undo();
        }

        [RedirectMethod]
        protected override void OnEnable()
        {
            BaseOnEnable();
            //begin mod
            if (m_sizeMode == SizeMode.Brush)
                m_toolController.SetBrush(this.m_brush, m_mousePosition, this.m_brushSize);
            else
                m_toolController.SetBrush((Texture2D)null, Vector3.zero, 1f);
            //end mod
            m_strokeXmin = 1080;
            m_strokeXmax = 0;
            m_strokeZmin = 1080;
            m_strokeZmax = 0;
            ushort[] backupHeights = Singleton<TerrainManager>.instance.BackupHeights;
            ushort[] rawHeights = Singleton<TerrainManager>.instance.RawHeights;
            for (int index1 = 0; index1 <= 1080; ++index1)
            {
                for (int index2 = 0; index2 <= 1080; ++index2)
                {
                    int index3 = index1 * 1081 + index2;
                    backupHeights[index3] = rawHeights[index3];
                }
            }
            Singleton<TerrainManager>.instance.RenderTopography = OptionsWrapper<Options>.Options.terrainTopography;
            Singleton<TransportManager>.instance.TunnelsVisible = true;
            //begin mod
            TerrainManager.instance.TransparentWater = true;
            //end mod
        }

        protected void BaseOnEnable()
        {
            if (!((UnityEngine.Object)m_toolController.CurrentTool != (UnityEngine.Object)this))
                return;
            m_toolController.CurrentTool = this;
        }

        [RedirectMethod]
        protected override void OnDisable()
        {
            BaseOnDisable();
            ToolCursor = (CursorInfo)null;
            Singleton<TransportManager>.instance.TunnelsVisible = false;
            Singleton<TerrainManager>.instance.RenderTopography = false;
            m_toolController.SetBrush((Texture2D)null, Vector3.zero, 1f);
            m_mouseLeftDown = false;
            m_mouseRightDown = false;
            m_mouseRayValid = false;
            //begin mod
            if (m_strokeInProgress)
            {
                EndStroke();
                m_strokeInProgress = false;
            }
            m_strokeEnded = false;
            TerrainManager.instance.TransparentWater = false;
            //end mod
        }

        protected void BaseOnDisable()
        {
            if ((UnityEngine.Object)ToolBase.cursorInfoLabel != (UnityEngine.Object)null && ToolBase.cursorInfoLabel.isVisible)
                ToolBase.cursorInfoLabel.isVisible = false;
            if (!((UnityEngine.Object)m_toolController.NextTool == (UnityEngine.Object)null) && m_toolController.NextTool.GetType() == typeof(BulldozeTool))
                return;
            Singleton<InfoManager>.instance.SetCurrentMode(InfoManager.InfoMode.None, InfoManager.SubInfoMode.Default);
        }

        [RedirectMethod]
        protected override void OnDestroy()
        {
            BaseOnDestroy();
            if (!Singleton<LoadingManager>.exists)
                return;
            Singleton<LoadingManager>.instance.m_levelLoaded -= new LoadingManager.LevelLoadedHandler(OnLevelLoaded);
        }

        protected void BaseOnDestroy()
        {
        }

        [RedirectMethod]
        protected override void OnToolUpdate()
        {
            switch (m_mode)
            {
                case TerrainTool.Mode.Shift:
                    ToolCursor = m_shiftCursor;
                    break;
                case TerrainTool.Mode.Level:
                    ToolCursor = m_levelCursor;
                    break;
                case TerrainTool.Mode.Soften:
                    ToolCursor = m_softenCursor;
                    break;
                case TerrainTool.Mode.Slope:
                    ToolCursor = m_slopeCursor;
                    break;
            }
        }

        [RedirectMethod]
        protected override void OnToolLateUpdate()
        {
            m_mouseRay = Camera.main.ScreenPointToRay(Input.mousePosition);
            m_mouseRayLength = Camera.main.farClipPlane;
            m_mouseRayValid = !m_toolController.IsInsideUI && Cursor.visible;
            //begin mod
            if (m_sizeMode == SizeMode.Brush)
                m_toolController.SetBrush(this.m_brush, m_mousePosition, this.m_brushSize);
            else
                m_toolController.SetBrush((Texture2D)null, Vector3.zero, 1f);
            //end mod
            ToolBase.OverrideInfoMode = false;
        }

        [RedirectMethod]
        public override void SimulationStep()
        {
            ToolBase.RaycastInput input = new ToolBase.RaycastInput(m_mouseRay, m_mouseRayLength);
            if (m_undoRequest && !m_strokeInProgress)
            {
                ApplyUndo();
                m_undoRequest = false;
            }
            else if (m_strokeEnded)
            {
                EndStroke();
                m_strokeEnded = false;
                m_strokeInProgress = false;
                //begin mod
                ditchHeights = null;
                //end mod
            }
            else
            {
                ToolBase.RaycastOutput output;
                if (!m_mouseRayValid || !ToolBase.RayCast(input, out output))
                    return;
                m_mousePosition = output.m_hitPos;
                if (m_mouseLeftDown == m_mouseRightDown)
                    return;
                //begin mod
                if (ditchHeights == null && isDitch)
                {
                    ditchHeights = new ushort[1168561];
                    const ushort trenchDepth = 20;
                    var diff = m_mouseLeftDown ? trenchDepth : -trenchDepth;
                    var finalStrength = m_strength * diff;
                    var i = 0;
                    foreach (var originalHeight in TerrainManager.instance.FinalHeights)
                    {
                        var from = originalHeight * 1.0f / 64.0f;
                        ditchHeights[i++] = (ushort)Math.Max(0, from + finalStrength);
                    }
                }
                //end mod
                m_strokeInProgress = true;
                ApplyBrush();
            }
        }

        [RedirectMethod]
        private int GetFreeUndoSpace()
        {
            int length = Singleton<TerrainManager>.instance.UndoBuffer.Length;
            if (m_undoList.Count > 0)
                return (length + m_undoList[0].pointer - m_undoBufferFreePointer) % length - 1;
            return length - 1;
        }

        [RedirectMethod]
        private void EndStroke()
        {
            int length = Singleton<TerrainManager>.instance.UndoBuffer.Length;
            int num1 = Math.Max(0, 1 + m_strokeXmax - m_strokeXmin) * Math.Max(0, 1 + m_strokeZmax - m_strokeZmin);
            if (num1 < 1)
                return;
            int num2;
            for (num2 = 0; GetFreeUndoSpace() < num1 && num2 < 10000; ++num2)
                m_undoList.RemoveAt(0);
            if (num2 >= 10000)
            {
                Debug.Log((object)"TerrainTool:EndStroke: unexpectedly terminated freeing loop, might be a bug.");
            }
            else
            {
                m_undoList.Add(new UndoStroke()
                {
                    xmin = m_strokeXmin,
                    xmax = m_strokeXmax,
                    zmin = m_strokeZmin,
                    zmax = m_strokeZmax,
                    pointer = m_undoBufferFreePointer
                });
                ushort[] undoBuffer = Singleton<TerrainManager>.instance.UndoBuffer;
                ushort[] backupHeights = Singleton<TerrainManager>.instance.BackupHeights;
                ushort[] rawHeights = Singleton<TerrainManager>.instance.RawHeights;
                for (int index1 = m_strokeZmin; index1 <= m_strokeZmax; ++index1)
                {
                    for (int index2 = m_strokeXmin; index2 <= m_strokeXmax; ++index2)
                    {
                        int index3 = index1 * 1081 + index2;
                        undoBuffer[m_undoBufferFreePointer++] = backupHeights[index3];
                        backupHeights[index3] = rawHeights[index3];
                        m_undoBufferFreePointer %= length;
                    }
                }
                m_strokeXmin = 1080;
                m_strokeXmax = 0;
                m_strokeZmin = 1080;
                m_strokeZmax = 0;
            }
        }

        [RedirectMethod]
        public new void ApplyUndo()
        {
            if (m_undoList.Count < 1)
                return;
            UndoStroke undoStroke = m_undoList[m_undoList.Count - 1];
            m_undoList.RemoveAt(m_undoList.Count - 1);
            ushort[] undoBuffer = Singleton<TerrainManager>.instance.UndoBuffer;
            ushort[] backupHeights = Singleton<TerrainManager>.instance.BackupHeights;
            ushort[] rawHeights = Singleton<TerrainManager>.instance.RawHeights;
            int length1 = Singleton<TerrainManager>.instance.UndoBuffer.Length;
            int length2 = Singleton<TerrainManager>.instance.RawHeights.Length;
            int index1 = undoStroke.pointer;
            for (int index2 = undoStroke.zmin; index2 <= undoStroke.zmax; ++index2)
            {
                for (int index3 = undoStroke.xmin; index3 <= undoStroke.xmax; ++index3)
                {
                    int index4 = index2 * 1081 + index3;
                    rawHeights[index4] = undoBuffer[index1];
                    backupHeights[index4] = undoBuffer[index1];
                    index1 = (index1 + 1) % length1;
                }
            }
            m_undoBufferFreePointer = undoStroke.pointer;
            for (int index2 = 0; index2 < length2; ++index2)
                backupHeights[index2] = rawHeights[index2];
            int num = 128;
            undoStroke.xmin = Math.Max(0, undoStroke.xmin - 2);
            undoStroke.xmax = Math.Min(1080, undoStroke.xmax + 2);
            undoStroke.zmin = Math.Max(0, undoStroke.zmin - 2);
            undoStroke.zmax = Math.Min(1080, undoStroke.zmax + 2);
            int minZ = undoStroke.zmin;
            while (minZ <= undoStroke.zmax)
            {
                int minX = undoStroke.xmin;
                while (minX <= undoStroke.xmax)
                {
                    TerrainModify.UpdateArea(minX, minZ, minX + num, minZ + num, true, false, false);
                    minX += num + 1;
                }
                minZ += num + 1;
            }
            m_strokeXmin = 1080;
            m_strokeXmax = 0;
            m_strokeZmin = 1080;
            m_strokeZmax = 0;
        }

        [RedirectMethod]
        private void ApplyBrush()
        {
            // Ported from the 1.17 TerrainTool.ApplyBrush (cost/dirt-buffer/game-area checks intentionally removed:
            // the mod keeps terraforming free and unlimited). Mod deltas: Single size mode and the Ditch tool.
            TerrainManager instance = Singleton<TerrainManager>.instance;
            float[] brushData = m_toolController.BrushData;
            //begin mod
            float num = m_sizeMode == SizeMode.Single ? 0f : m_brushSize * 0.5f;
            //end mod
            float num2 = 16f;
            int num3 = 1080;
            ushort[] rawHeights = instance.RawHeights;
            ushort[] finalHeights = instance.FinalHeights;
            float strength = m_strength;
            int num4 = 3;
            float num5 = 1f / 64f;
            float num6 = 64f;
            Vector3 mousePosition = m_mousePosition;
            Vector3 vector = m_endPosition - m_startPosition;
            vector.y = 0f;
            float num7 = vector.sqrMagnitude;
            if (num7 != 0f)
            {
                num7 = 1f / num7;
            }
            float num8 = 20f;
            int num15 = Mathf.Max((int)((mousePosition.x - num) / num2 + (float)num3 * 0.5f), 0);
            int num16 = Mathf.Max((int)((mousePosition.z - num) / num2 + (float)num3 * 0.5f), 0);
            int num17 = Mathf.Min((int)((mousePosition.x + num) / num2 + (float)num3 * 0.5f) + 1, num3);
            int num18 = Mathf.Min((int)((mousePosition.z + num) / num2 + (float)num3 * 0.5f) + 1, num3);
            if (m_mode == TerrainTool.Mode.Shift)
            {
                if (m_mouseRightDown)
                {
                    num8 = 0f - num8;
                }
            }
            else if (m_mode == TerrainTool.Mode.Soften && m_mouseRightDown)
            {
                num4 = 10;
            }
            int width = num17 - num15 + 1;
            int height = num18 - num16 + 1;
            //begin mod
            if (m_tempBuffer == null || m_tempBuffer.Length < width * height)
            {
                m_tempBuffer = new ushort[width * height];
            }
            //end mod
            for (int i = num16; i <= num18; i++)
            {
                float num19 = ((float)i - (float)num3 * 0.5f) * num2;
                float num20 = (num19 - mousePosition.z + num) / m_brushSize * 64f - 0.5f;
                int num21 = Mathf.Clamp(Mathf.FloorToInt(num20), 0, 63);
                int num22 = Mathf.Clamp(Mathf.CeilToInt(num20), 0, 63);
                for (int j = num15; j <= num17; j++)
                {
                    float num23 = ((float)j - (float)num3 * 0.5f) * num2;
                    float num24 = (num23 - mousePosition.x + num) / m_brushSize * 64f - 0.5f;
                    int num25 = Mathf.Clamp(Mathf.FloorToInt(num24), 0, 63);
                    int num26 = Mathf.Clamp(Mathf.CeilToInt(num24), 0, 63);
                    int num27 = rawHeights[i * (num3 + 1) + j];
                    float num28 = (float)num27 * num5;
                    float num29 = 0f;
                    float num30 = brushData[num21 * 64 + num25];
                    float num31 = brushData[num21 * 64 + num26];
                    float num32 = brushData[num22 * 64 + num25];
                    float num33 = brushData[num22 * 64 + num26];
                    float num34 = num30 + (num31 - num30) * (num24 - (float)num25);
                    float num35 = num32 + (num33 - num32) * (num24 - (float)num25);
                    float num36 = num34 + (num35 - num34) * (num20 - (float)num21);
                    //begin mod
                    if (m_sizeMode == SizeMode.Single)
                    {
                        num36 = 1f;
                    }
                    //end mod
                    num36 *= strength;
                    if (num36 <= 0f)
                    {
                        m_tempBuffer[(i - num16) * width + j - num15] = (ushort)num27;
                        continue;
                    }
                    //begin mod
                    if (isDitch)
                    {
                        num29 = ditchHeights[i * (num3 + 1) + j];
                    }
                    else
                    //end mod
                    if (m_mode == TerrainTool.Mode.Shift)
                    {
                        num29 = (float)finalHeights[i * (num3 + 1) + j] * num5 + num8;
                    }
                    else if (m_mode == TerrainTool.Mode.Level)
                    {
                        num29 = m_startPosition.y;
                    }
                    else if (m_mode == TerrainTool.Mode.Soften)
                    {
                        int num37 = Mathf.Max(j - num4, 0);
                        int num38 = Mathf.Max(i - num4, 0);
                        int num39 = Mathf.Min(j + num4, num3);
                        int num40 = Mathf.Min(i + num4, num3);
                        float num41 = 0f;
                        for (int k = num38; k <= num40; k++)
                        {
                            for (int l = num37; l <= num39; l++)
                            {
                                float num42 = 1f - (float)((l - j) * (l - j) + (k - i) * (k - i)) / (float)(num4 * num4);
                                if (num42 > 0f)
                                {
                                    num29 += (float)finalHeights[k * (num3 + 1) + l] * (num5 * num42);
                                    num41 += num42;
                                }
                            }
                        }
                        num29 = ((!(num41 > 0.001f)) ? ((float)finalHeights[i * (num3 + 1) + j]) : (num29 / num41));
                    }
                    else if (m_mode == TerrainTool.Mode.Slope)
                    {
                        float num43 = ((float)j - (float)num3 * 0.5f) * num2;
                        float num44 = ((float)i - (float)num3 * 0.5f) * num2;
                        float t = ((num43 - m_startPosition.x) * vector.x + (num44 - m_startPosition.z) * vector.z) * num7;
                        num29 = Mathf.Lerp(m_startPosition.y, m_endPosition.y, t);
                    }
                    float num45 = num29;
                    num29 = Mathf.Lerp(num28, num29, num36);
                    int num46 = Mathf.Clamp(Mathf.RoundToInt(num29 * num6), 0, 65535);
                    if (num46 == num27)
                    {
                        int num47 = Mathf.Clamp(Mathf.RoundToInt(num45 * num6), 0, 65535);
                        if (num47 > num27)
                        {
                            if ((num29 - num28) * num6 > (float)Singleton<SimulationManager>.instance.m_randomizer.Int32(0, 10000) * 0.0001f)
                            {
                                num46++;
                            }
                        }
                        else if (num47 < num27 && (num28 - num29) * num6 > (float)Singleton<SimulationManager>.instance.m_randomizer.Int32(0, 10000) * 0.0001f)
                        {
                            num46--;
                        }
                    }
                    m_tempBuffer[(i - num16) * width + j - num15] = (ushort)num46;
                }
            }
            for (int m = num16; m <= num18; m++)
            {
                for (int n = num15; n <= num17; n++)
                {
                    int num52 = rawHeights[m * (num3 + 1) + n];
                    int num53 = m_tempBuffer[(m - num16) * width + n - num15];
                    if (num53 != num52)
                    {
                        rawHeights[m * (num3 + 1) + n] = (ushort)num53;
                        m_strokeXmin = Math.Min(m_strokeXmin, n);
                        m_strokeXmax = Math.Max(m_strokeXmax, n);
                        m_strokeZmin = Math.Min(m_strokeZmin, m);
                        m_strokeZmax = Math.Max(m_strokeZmax, m);
                    }
                }
            }
            TerrainModify.UpdateArea(num15 - 2, num16 - 2, num17 + 2, num18 + 2, true, false, false);
        }

        public enum SizeMode
        {
            Brush,
            Single,
        }
    }
}
