using System.IO;
using Spine.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pokemon.CardPack.Editor
{
    internal sealed class PackCardMakerWindow : EditorWindow
    {
        private const string CardFolder = "Assets/_CardPack/Data/Cards";
        private const string PrefabGuid = "a73010815478e7b4694adc18ac4b056c";
        [SerializeField] private PackCard source;
        [SerializeField] private PackCard draft;
        private SerializedObject fields;
        private Vector2 scroll;
        private Scene previewScene;
        private RenderTexture previewImage;
        private Camera previewCamera;
        private Canvas previewCanvas;
        private PackCardView previewCard;
        private PackCardView cardTemplate;
        private bool previewDirty;
        private bool previewDetails;
        private SkeletonGraphic[] previewSkeletons = System.Array.Empty<SkeletonGraphic>();
        private double previewTime;
        private float previewTilt;
        private const float TiltLimit = 55f;
        private const float DragThreshold = 4f;
        private Vector2 previewPress;
        private float tiltAtPress;
        private bool draggedPreview;
        private bool viewChanged;

        /// <summary>打开卡牌制作工具，首次打开时读取项目窗口选中的卡牌。</summary>
        [MenuItem("工具/卡包/卡牌制作")]
        private static void Open()
        {
            var window = GetWindow<PackCardMakerWindow>();
            if (Selection.activeObject is PackCard selected && !window.hasUnsavedChanges)
                window.Edit(selected);
            window.Show();
        }

        /// <summary>恢复编辑草稿和撤销后的预览刷新。</summary>
        private void OnEnable()
        {
            titleContent = new GUIContent("卡牌制作");
            minSize = new Vector2(630, 520);
            saveChangesMessage = "保存当前卡牌的修改？";
            if (draft == null)
                Edit(source);
            else
                BindDraftFields();
            previewDirty = true;
            Undo.undoRedoPerformed += RefreshDraft;
            EditorApplication.update += RequestAnimationFrame;
        }

        /// <summary>释放编辑器预览场景、渲染纹理和序列化视图。</summary>
        private void OnDisable()
        {
            Undo.undoRedoPerformed -= RefreshDraft;
            EditorApplication.update -= RequestAnimationFrame;
            fields?.Dispose();
            if (previewScene.IsValid())
                EditorSceneManager.ClosePreviewScene(previewScene);
            if (previewImage != null)
                DestroyImmediate(previewImage);
        }

        /// <summary>在关闭窗口时释放临时卡面配置。</summary>
        private void OnDestroy()
        {
            if (draft != null)
                DestroyImmediate(draft);
        }

        /// <summary>在撤销或重做后重新绘制草稿。</summary>
        private void RefreshDraft()
        {
            hasUnsavedChanges = source == null || JsonUtility.ToJson(draft) != JsonUtility.ToJson(source);
            previewDirty = true;
            Repaint();
        }

        /// <summary>创建与项目资源隔离的可编辑草稿。</summary>
        /// <param name="card">要编辑的资源，空值表示制作新卡。</param>
        private void Edit(PackCard card)
        {
            fields?.Dispose();
            if (draft != null)
                DestroyImmediate(draft);
            source = card;
            previewDetails = false;
            draft = card != null ? Instantiate(card) : CreateInstance<PackCard>();
            BindDraftFields();
            hasUnsavedChanges = false;
            previewDirty = true;
        }

        /// <summary>为新建和恢复的临时草稿绑定可编辑字段。</summary>
        private void BindDraftFields()
        {
            draft.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
            fields = new SerializedObject(draft);
        }

        /// <summary>确认切换卡牌时是否放弃当前草稿。</summary>
        private bool CanSwitch()
        {
            return !hasUnsavedChanges || EditorUtility.DisplayDialog("切换卡牌", "放弃当前草稿的修改？", "放弃修改", "继续编辑");
        }

        /// <summary>绘制卡牌资源选择、外观配置、词条和实时预览。</summary>
        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                var selected = (PackCard)EditorGUILayout.ObjectField(source, typeof(PackCard), false);
                if (selected != source && CanSwitch())
                    Edit(selected);
                if (GUILayout.Button("新建卡牌", EditorStyles.toolbarButton) && CanSwitch())
                {
                    GUI.FocusControl(null);
                    Edit(null);
                    scroll = Vector2.zero;
                    ShowNotification(new GUIContent("已新建空白草稿，请选择对战卡牌"));
                }
                using (new EditorGUI.DisabledScope(!CanSave()))
                    if (GUILayout.Button(source == null ? "创建卡牌资源" : "保存修改", EditorStyles.toolbarButton))
                        SaveChanges();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                using (var left = new EditorGUILayout.ScrollViewScope(scroll, GUILayout.Width(position.width * .56f)))
                {
                    scroll = left.scrollPosition;
                    fields.Update();
                    EditorGUILayout.LabelField(source == null ? "新卡草稿" : "卡牌信息", EditorStyles.boldLabel);
                    DrawField("stats", "对战卡牌");
                    DrawField("edition", "卡面标题");
                    DrawField("grade", "卡牌品质");
                    var grade = (CardGrade)fields.FindProperty("grade").intValue;
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("卡面制作", EditorStyles.boldLabel);
                    DrawField("printFace", "共享基础卡面（可选）");
                    bool printed = fields.FindProperty("printFace").objectReferenceValue != null;
                    if (printed)
                    {
                        DrawField("printName", "印刷卡名称");
                        DrawField("printMaterial", "印刷工艺材质");
                        var material = fields.FindProperty("printMaterial").objectReferenceValue as Material;
                        if (material != null && material.HasProperty("_Process"))
                        {
                            var process = (GemPrintProcess)Mathf.RoundToInt(material.GetFloat("_Process"));
                            if (process == GemPrintProcess.Energy) DrawField("printEnergy", "纹章属性");
                            if (process == GemPrintProcess.Stamp) DrawField("stampOnLeft", "印章放在左侧");
                        }
                        DrawField("printNumber", "宝石包印刷编号（0 保留底图编号）");
                    }
                    else
                        DrawIllustrationFields(grade);
                    EditorGUILayout.Space();
                    int minimum = CardTraitPool.MinimumCount(grade);
                    string count = minimum == CardTraitPool.MaxCount ? minimum.ToString() : $"{minimum}～{CardTraitPool.MaxCount}";
                    EditorGUILayout.HelpBox(minimum == 0
                        ? "获得时随机抽取 0～4 个词条，无品质保底。"
                        : $"获得时随机抽取 {count} 个词条，至少 1 个为 {grade}。", MessageType.Info);
                    if (fields.ApplyModifiedProperties())
                    {
                        hasUnsavedChanges = true;
                        previewDirty = true;
                    }
                    if (draft.IsPrint && !CanSave())
                        EditorGUILayout.HelpBox("请填写印刷卡名称，并选择工艺材质。普通卡可选 Plain。", MessageType.Info);
                    else if (!draft.IsPrint && draft.Stats == null)
                        EditorGUILayout.HelpBox("将 CardStats 资源拖入「对战卡牌」，或点击字段右侧的小圆圈选择。", MessageType.Info);
                    else if (!CanSave() && draft.IllustrationSource == CardIllustrationSource.Template)
                        EditorGUILayout.HelpBox("请先在共用卡牌预制体的 Subject 中配置主体插画。", MessageType.Info);
                    else if (!CanSave())
                        EditorGUILayout.HelpBox(draft.IllustrationSource == CardIllustrationSource.Spine
                            ? "请选择含有动画的 Spine 骨骼数据（SkeletonDataAsset）。"
                            : "再指定「插图 Sprite」或「插画预制体」中的一项，即可预览并保存。", MessageType.Info);
                }
                using (new EditorGUILayout.VerticalScope())
                {
                    bool ready = CanSave();
                    using (new EditorGUI.DisabledScope(!ready))
                    {
                        EditorGUILayout.LabelField("预览转角");
                        EditorGUI.BeginChangeCheck();
                        previewTilt = EditorGUILayout.Slider(previewTilt, -TiltLimit, TiltLimit);
                        if (EditorGUI.EndChangeCheck())
                            viewChanged = true;
                    }
                    Rect area = GUILayoutUtility.GetRect(100, 100, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
                    HandlePreviewInput(area, ready);
                    if (Event.current.type == EventType.Repaint && ready)
                    {
                        if (previewDirty)
                            RenderPreview();
                        else if (viewChanged || previewSkeletons.Length > 0)
                            AdvancePreview();
                        viewChanged = false;
                        GUI.DrawTexture(area, previewImage, ScaleMode.ScaleToFit, false);
                    }
                }
            }
        }

        /// <summary>在卡面上左右拖动时旋转预览，单击全幅卡时切换详情。</summary>
        /// <param name="area">预览纹理在编辑器窗口内的显示区域。</param>
        /// <param name="ready">当前草稿能否生成预览。</param>
        private void HandlePreviewInput(Rect area, bool ready)
        {
            int id = GUIUtility.GetControlID(FocusType.Passive, area);
            Event input = Event.current;
            EventType type = input.GetTypeForControl(id);
            if (type == EventType.MouseDown && input.button == 0 && ready && !previewDirty &&
                area.Contains(input.mousePosition) && IsOverPreviewCard(area, input.mousePosition))
            {
                GUIUtility.hotControl = id;
                previewPress = input.mousePosition;
                tiltAtPress = previewTilt;
                draggedPreview = false;
                input.Use();
            }
            if (GUIUtility.hotControl != id || input.button != 0 ||
                (type != EventType.MouseDrag && type != EventType.MouseUp))
                return;

            Vector2 delta = input.mousePosition - previewPress;
            draggedPreview |= delta.sqrMagnitude >= DragThreshold * DragThreshold;
            if (draggedPreview)
            {
                float width = Mathf.Min(area.width, area.height * previewImage.width / previewImage.height);
                previewTilt = Mathf.Clamp(tiltAtPress + delta.x * 2f * TiltLimit / width, -TiltLimit, TiltLimit);
                viewChanged = true;
            }
            if (type == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                if (!draggedPreview && draft.ArtLayout == CardArtLayout.Full && IsOverPreviewCard(area, input.mousePosition))
                {
                    previewDetails = !previewDetails;
                    previewCard.SetDetailsVisible(previewDetails);
                    Canvas.ForceUpdateCanvases();
                    viewChanged = true;
                }
            }
            input.Use();
            Repaint();
        }

        /// <summary>按预览图等比缩放后的位置判断鼠标是否位于卡面上。</summary>
        /// <param name="area">绘制预览图的区域。</param>
        /// <param name="position">鼠标在窗口内的位置。</param>
        private bool IsOverPreviewCard(Rect area, Vector2 position)
        {
            float scale = Mathf.Min(area.width / previewImage.width, area.height / previewImage.height);
            Vector2 offset = (position - area.center) / scale;
            Vector2 point = new Vector2(previewImage.width * .5f + offset.x, previewImage.height * .5f - offset.y);
            return previewCard.ContainsFacePoint(point, previewCamera);
        }

        /// <summary>绘制组合卡面的材质、插图来源及排版字段。</summary>
        /// <param name="grade">当前卡牌的游戏品质。</param>
        private void DrawIllustrationFields(CardGrade grade)
        {
            DrawField("stock", "卡体样式");
            if (grade >= CardGrade.SSR)
                DrawField("finish", "箔光效果");
            else
                EditorGUILayout.LabelField("箔光效果", "无");
            if (grade == CardGrade.SSR)
                DrawField("ssrLayout", "插图布局");
            else
                EditorGUILayout.LabelField("插图布局", grade == CardGrade.UR ? "全幅插图" : "上方画框");
            DrawField("backgroundSprite", "背景 Sprite（可选）");
            DrawField("illustrationSource", "主体插图来源");
            var artSource = (CardIllustrationSource)fields.FindProperty("illustrationSource").enumValueIndex;
            if (artSource == CardIllustrationSource.Spine)
                DrawSpineFields();
            else if (artSource == CardIllustrationSource.Template)
                EditorGUILayout.HelpBox("使用 PackCard 的 Art Window / Subject 中配置的 Sprite、Spine 动画或插画预制体。", MessageType.Info);
            else
            {
                DrawField("illustration", "插图 Sprite");
                using (new EditorGUI.DisabledScope(fields.FindProperty("illustration").objectReferenceValue != null))
                {
                    var artwork = fields.FindProperty("artwork");
                    artwork.objectReferenceValue = EditorGUILayout.ObjectField("插画预制体", artwork.objectReferenceValue,
                        typeof(RectTransform), false);
                }
            }
            DrawField("illustrationScale", "插图缩放");
            DrawField("illustrationOffset", "位置偏移");
            if (GUILayout.Button("重置插图位置和缩放"))
            {
                GUI.FocusControl(null);
                fields.FindProperty("illustrationScale").floatValue = 1f;
                fields.FindProperty("illustrationOffset").vector2Value = Vector2.zero;
            }
        }

        /// <summary>显示骨骼资源及其动作列表，更换骨骼时选择可用的待机或首个动作。</summary>
        private void DrawSpineFields()
        {
            DrawField("spineData", "Spine 骨骼数据");
            var asset = fields.FindProperty("spineData").objectReferenceValue as SkeletonDataAsset;
            var data = asset == null ? null : asset.GetSkeletonData(true);
            if (data == null || data.Animations.Count == 0)
                return;

            var clip = fields.FindProperty("spineAnimation");
            var names = new string[data.Animations.Count];
            for (int i = 0; i < names.Length; i++)
                names[i] = data.Animations.Items[i].Name;
            int index = System.Array.IndexOf(names, clip.stringValue);
            if (index < 0)
                index = Mathf.Max(0, System.Array.IndexOf(names, "standby_loop"));
            clip.stringValue = names[EditorGUILayout.Popup("播放动作", index, names)];
        }

        /// <summary>绘制带有中文标签的序列化字段。</summary>
        /// <param name="name">卡面配置的字段名。</param>
        /// <param name="label">制作工具中显示的中文名称。</param>
        private void DrawField(string name, string label)
        {
            EditorGUILayout.PropertyField(fields.FindProperty(name), new GUIContent(label), true);
        }

        /// <summary>检查卡面是否具备开包展示所需的数据和插图。</summary>
        private bool CanSave()
        {
            if (draft.IsPrint)
                return !string.IsNullOrWhiteSpace(draft.DisplayName) && draft.PrintMaterial != null;
            if (draft.IllustrationSource == CardIllustrationSource.Template)
                return draft.Stats != null && GetCardTemplate().HasTemplateArtwork;
            return draft.Stats != null && (draft.IllustrationSource == CardIllustrationSource.Spine
                ? draft.SpineClip != null : draft.Illustration != null || draft.Artwork != null);
        }

        /// <summary>读取制作工具和开包展示共用的卡牌预制体。</summary>
        private PackCardView GetCardTemplate()
        {
            if (cardTemplate == null)
                cardTemplate = AssetDatabase.LoadAssetAtPath<PackCardView>(AssetDatabase.GUIDToAssetPath(PrefabGuid));
            return cardTemplate;
        }

        /// <summary>预制体或其美术资源修改后，重新生成当前预览。</summary>
        private void OnProjectChange()
        {
            previewDirty = true;
            Repaint();
        }

        /// <summary>创建新卡面资源或就地更新原资源，并保留现有卡池引用。</summary>
        public override void SaveChanges()
        {
            if (!CanSave())
            {
                ShowNotification(new GUIContent("请先设置对战卡牌和插图"));
                return;
            }
            if (source == null)
            {
                string path = EditorUtility.SaveFilePanelInProject("创建卡牌资源", draft.DisplayName + draft.Edition,
                    "asset", "选择卡牌资源位置", CardFolder);
                if (string.IsNullOrEmpty(path))
                    return;
                if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                {
                    ShowNotification(new GUIContent("该位置已有资源，请选择新文件名"));
                    return;
                }
                CreateCardAsset(path);
            }
            else
            {
                Undo.RecordObject(source, "保存卡牌");
                draft.name = source.name;
                var flags = source.hideFlags;
                EditorUtility.CopySerialized(draft, source);
                source.hideFlags = flags;
                EditorUtility.SetDirty(source);
            }
            AssetDatabase.SaveAssetIfDirty(source);
            base.SaveChanges();
            ShowNotification(new GUIContent("卡牌已保存"));
        }

        /// <summary>将草稿复制为可独立引用的新卡牌资源。</summary>
        /// <param name="path">项目中新卡牌的保存路径。</param>
        private void CreateCardAsset(string path)
        {
            var card = Instantiate(draft);
            card.hideFlags = HideFlags.None;
            card.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(card, path);
            source = card;
            fields.Update();
            fields.FindProperty("collectionId").stringValue = AssetDatabase.AssetPathToGUID(path);
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>在独立的预览场景中用开包预制体绘制当前草稿。</summary>
        private void RenderPreview()
        {
            if (!previewScene.IsValid())
            {
                previewScene = EditorSceneManager.NewPreviewScene();
                var cameraObject = new GameObject("Card Preview Camera", typeof(Camera));
                SceneManager.MoveGameObjectToScene(cameraObject, previewScene);
                previewCamera = cameraObject.GetComponent<Camera>();
                previewCamera.enabled = false;
                previewCamera.scene = previewScene;
                previewCamera.orthographic = true;
                previewCamera.orthographicSize = 275;
                previewCamera.clearFlags = CameraClearFlags.SolidColor;
                previewCamera.backgroundColor = new Color(.46f, .53f, .65f);
                previewCamera.transform.position = Vector3.back * 350;
                int previewWidth = Mathf.CeilToInt((GetCardTemplate().CardSize.x + 40f) * 1.5f);
                previewImage = new RenderTexture(previewWidth, 825, 24) { hideFlags = HideFlags.HideAndDontSave };
                previewCamera.targetTexture = previewImage;
                var canvasObject = new GameObject("Card Preview Canvas", typeof(RectTransform), typeof(Canvas));
                SceneManager.MoveGameObjectToScene(canvasObject, previewScene);
                previewCanvas = canvasObject.GetComponent<Canvas>();
                previewCanvas.renderMode = RenderMode.WorldSpace;
                previewCanvas.worldCamera = previewCamera;
            }
            if (previewCard != null)
                DestroyImmediate(previewCard.gameObject);
            previewCard = Instantiate(GetCardTemplate(), previewCanvas.transform, false);
            previewCard.ShowPreview(draft);
            previewDetails &= draft.ArtLayout == CardArtLayout.Full;
            if (previewDetails)
                previewCard.SetDetailsVisible(true);
            previewCard.SetPreviewTilt(previewTilt);
            previewSkeletons = previewCard.GetComponentsInChildren<SkeletonGraphic>();
            previewTime = EditorApplication.timeSinceStartup;
            Canvas.ForceUpdateCanvases();
            previewCamera.Render();
            previewDirty = false;
        }

        /// <summary>仅在有效动画预览中以每秒最多三十帧请求窗口重绘。</summary>
        private void RequestAnimationFrame()
        {
            if (previewCard != null && previewSkeletons.Length > 0 && !previewDirty &&
                EditorApplication.timeSinceStartup - previewTime >= 1.0 / 30.0)
                Repaint();
        }

        /// <summary>按经过的编辑器时间推进当前预览的骨骼并重新绘制卡面。</summary>
        private void AdvancePreview()
        {
            previewCard.SetPreviewTilt(previewTilt);
            double now = EditorApplication.timeSinceStartup;
            float elapsed = Mathf.Min((float)(now - previewTime), 0.1f);
            previewTime = now;
            foreach (var graphic in previewSkeletons)
            {
                graphic.Update(elapsed);
                graphic.UpdateMesh();
            }
            previewCamera.Render();
        }
    }
}
