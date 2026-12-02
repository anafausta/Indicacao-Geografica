using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using OdisseiaVR.Tour;

namespace OdisseiaVR.EditorTools
{
    public class OdisseiaGamificationBuilder : EditorWindow
    {
        [Header("Opcional — Fonte Plus Jakarta Sans SDF")]
        [SerializeField] private TMP_FontAsset fontBold;
        [SerializeField] private TMP_FontAsset fontSemiBold;
        [SerializeField] private TMP_FontAsset fontRegular;

        // Paleta oficial OdisseiaVR
        private static readonly Color32 ColSurface          = new Color32(18, 22, 30, 238);   // #12161E (93% Glass)
        private static readonly Color32 ColSurfaceVariant   = new Color32(26, 32, 44, 215);   // #1A202C (Cards)
        private static readonly Color32 ColSurfaceSoft      = new Color32(26, 32, 44, 155);   // Mini-cards rodapé
        private static readonly Color32 ColPrimary          = new Color32(245, 183, 56, 255); // #F5B738 (Dourado Âmbar)
        private static readonly Color32 ColPrimaryBadgeBg   = new Color32(245, 183, 56, 38);
        private static readonly Color32 ColOnPrimary        = new Color32(26, 19, 0, 255);    // #1A1300
        private static readonly Color32 ColSecondary        = new Color32(0, 217, 245, 255);  // #00D9F5 (Ciano XR)
        private static readonly Color32 ColSecondarySoft    = new Color32(0, 217, 245, 42);
        private static readonly Color32 ColSuccess          = new Color32(26, 179, 51, 255);  // #1AB333 (Verde)
        private static readonly Color32 ColSuccessSoft      = new Color32(26, 179, 51, 45);
        private static readonly Color32 ColError            = new Color32(204, 51, 26, 255);  // #CC331A (Coral)
        private static readonly Color32 ColErrorSoft        = new Color32(204, 51, 26, 45);
        private static readonly Color32 ColOnSurface        = new Color32(235, 238, 245, 255);// #EBEEF5
        private static readonly Color32 ColOnSurfaceVariant = new Color32(180, 190, 203, 255);// #B4BECB
        private static readonly Color32 ColBorderGlass      = new Color32(255, 255, 255, 42);
        private static readonly Color32 ColDivider          = new Color32(255, 255, 255, 32);

        [MenuItem("OdisseiaVR/Construir UI de Placar e Resumo (Automático)")]
        public static void ShowWindow()
        {
            var win = GetWindow<OdisseiaGamificationBuilder>("OdisseiaVR Gamificação");
            win.minSize = new Vector2(420, 240);
        }

        [MenuItem("OdisseiaVR/Gerar Placar e Resumo Rápido na TourScene")]
        public static void BuildQuick()
        {
            BuildGamificationUI(null, null, null);
        }

        private void OnGUI()
        {
            GUILayout.Space(10);
            EditorGUILayout.LabelField("Gerador Automático — Placar & Resumo da Expedição", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Cria automaticamente o QuizScoreCounter acima do PainelQuiz e o painel TourSummaryUI " +
                "na cena aberta, conectando todas as referências no TourManager.",
                MessageType.Info);

            GUILayout.Space(8);
            fontBold = (TMP_FontAsset)EditorGUILayout.ObjectField("Plus Jakarta Bold (Opcional)", fontBold, typeof(TMP_FontAsset), false);
            fontSemiBold = (TMP_FontAsset)EditorGUILayout.ObjectField("Plus Jakarta SemiBold (Opcional)", fontSemiBold, typeof(TMP_FontAsset), false);
            fontRegular = (TMP_FontAsset)EditorGUILayout.ObjectField("Plus Jakarta Regular (Opcional)", fontRegular, typeof(TMP_FontAsset), false);

            GUILayout.Space(16);
            GUI.backgroundColor = new Color(0.96f, 0.72f, 0.22f);
            if (GUILayout.Button("GERAR UI E CONECTAR NO TOURMANAGER", GUILayout.Height(42)))
            {
                BuildGamificationUI(fontBold, fontSemiBold, fontRegular);
            }
            GUI.backgroundColor = Color.white;
        }

        public static void BuildGamificationUI(TMP_FontAsset fBold, TMP_FontAsset fSemi, TMP_FontAsset fReg)
        {
            TourUIManager uiManager = FindFirst<TourUIManager>();
            TourManager tourManager = FindFirst<TourManager>();

            Canvas quizCanvas = ResolveQuizCanvas(uiManager);
            if (quizCanvas == null)
            {
                EditorUtility.DisplayDialog(
                    "Erro",
                    "Não foi possível localizar o Canvas 'PainelQuiz' na cena atual. Verifique se a TourScene está aberta.",
                    "OK");
                return;
            }

            RectTransform canvasRect = quizCanvas.GetComponent<RectTransform>();
            RectTransform referencePanelRect = FindReferencePanelRect(quizCanvas.transform, canvasRect);

            // 1. Constrói a barra flutuante acima do PainelQuiz
            QuizScoreCounterUI counterUI = BuildScoreCounter(quizCanvas.transform, referencePanelRect, fBold, fSemi);

            // 2. Constrói o painel de Resumo da Expedição
            TourSummaryUI summaryUI = BuildSummaryPanel(quizCanvas.transform, referencePanelRect, fBold, fSemi, fReg);

            // 3. Conecta automaticamente no TourManager
            if (tourManager != null)
            {
                SerializedObject soTour = new SerializedObject(tourManager);
                var propCounter = soTour.FindProperty("scoreCounterUI");
                var propSummary = soTour.FindProperty("summaryUI");
                if (propCounter != null) propCounter.objectReferenceValue = counterUI;
                if (propSummary != null) propSummary.objectReferenceValue = summaryUI;
                soTour.ApplyModifiedProperties();
                EditorUtility.SetDirty(tourManager);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"<color=#00D9F5><b>[OdisseiaVR UI]</b></color> <b>QuizScoreCounter</b> e <b>TourSummaryUI</b> criados dentro de <b>{quizCanvas.name}</b> e conectados no TourManager! Pressione <b>Ctrl + S</b> para salvar.");
        }

        /// <summary>
        /// Localiza o Canvas do Quiz mesmo quando TourUIManager está em um GameObject controlador separado.
        /// </summary>
        private static Canvas ResolveQuizCanvas(TourUIManager uiManager)
        {
            if (uiManager != null)
            {
                // 1. Tenta se TourUIManager estiver dentro de um Canvas
                Canvas parent = uiManager.GetComponentInParent<Canvas>(true);
                if (parent != null) return parent;

                // 2. Inspeciona as propriedades serializadas do TourUIManager para achar a UI vinculada
                SerializedObject so = new SerializedObject(uiManager);
                SerializedProperty it = so.GetIterator();
                while (it.NextVisible(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null)
                        continue;

                    if (it.objectReferenceValue is GameObject go)
                    {
                        Canvas c = go.GetComponentInParent<Canvas>(true);
                        if (c != null) return c;
                    }
                    else if (it.objectReferenceValue is Component comp)
                    {
                        Canvas c = comp.GetComponentInParent<Canvas>(true);
                        if (c != null) return c;
                    }
                }
            }

            // 3. Busca pelo nome oficial na cena ("PainelQuiz")
            GameObject painelQuizObj = GameObject.Find("PainelQuiz");
            if (painelQuizObj != null)
            {
                Canvas c = painelQuizObj.GetComponent<Canvas>() ?? painelQuizObj.GetComponentInParent<Canvas>(true);
                if (c != null) return c;
            }

            // 4. Fallback: qualquer Canvas WorldSpace que não seja o de HotspotPopup
            foreach (Canvas c in FindAll<Canvas>())
            {
                if (c.renderMode == RenderMode.WorldSpace && !c.name.ToLowerInvariant().Contains("hotspot"))
                    return c;
            }

            return null;
        }

        /// <summary>
        /// Encontra o RectTransform do painel interno do Quiz para alinhar o contador exatamente acima dele.
        /// </summary>
        private static RectTransform FindReferencePanelRect(Transform canvasTransform, RectTransform fallbackRect)
        {
            foreach (Transform child in canvasTransform)
            {
                string n = child.name.ToLowerInvariant();
                if (n.Contains("panel") || n.Contains("painel") || n.Contains("quiz"))
                {
                    if (child is RectTransform rt && rt.sizeDelta.x > 200f && rt.sizeDelta.y > 150f)
                        return rt;
                }
            }
            return fallbackRect;
        }

        // =========================================================================
        // 1. BARRA FLUTUANTE DE PLACAR (QuizScoreCounter — 520x72)
        // =========================================================================
        private static QuizScoreCounterUI BuildScoreCounter(Transform canvasRoot, RectTransform refRect, TMP_FontAsset fBold, TMP_FontAsset fSemi)
        {
            Transform existing = canvasRoot.Find("QuizScoreCounter");
            if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

            GameObject root = CreateUIObject("QuizScoreCounter", canvasRoot);
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(520f, 72f);

            // Posiciona 24px acima da borda superior do PainelQuiz
            float refHeight = refRect.rect.height > 10f ? refRect.rect.height : refRect.sizeDelta.y;
            float topOfQuiz = refRect.anchoredPosition.y + (refHeight * (1f - refRect.pivot.y));
            rt.anchoredPosition = new Vector2(refRect.anchoredPosition.x, topOfQuiz + 24f + 36f);

            Image bg = root.AddComponent<Image>();
            bg.color = ColSurface;
            AddOutline(root, ColBorderGlass, 1.5f);

            HorizontalLayoutGroup hlg = root.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(24, 24, 10, 10);
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            TextMeshProUGUI hitsTxt = CreateCounterSlot(root.transform, "Slot_Acertos", "✓", "0", "ACERTOS", ColSuccess, ColSuccessSoft, ColOnSurfaceVariant, fBold, fSemi);
            CreateVerticalDivider(root.transform, 34f);
            TextMeshProUGUI errorsTxt = CreateCounterSlot(root.transform, "Slot_Erros", "✕", "0", "ERROS", ColError, ColErrorSoft, ColOnSurfaceVariant, fBold, fSemi);
            CreateVerticalDivider(root.transform, 34f);
            TextMeshProUGUI progressTxt = CreateCounterSlot(root.transform, "Slot_Progresso", "✦", "1 / 5", "QUESTÃO", ColSecondary, ColSecondarySoft, ColSecondary, fBold, fSemi);

            QuizScoreCounterUI component = root.AddComponent<QuizScoreCounterUI>();
            SerializedObject so = new SerializedObject(component);
            so.FindProperty("hitsText").objectReferenceValue = hitsTxt;
            so.FindProperty("errorsText").objectReferenceValue = errorsTxt;
            so.FindProperty("progressText").objectReferenceValue = progressTxt;
            so.ApplyModifiedProperties();

            return component;
        }

        private static TextMeshProUGUI CreateCounterSlot(
            Transform parent, string name, string symbol, string initialVal, string label,
            Color32 accentColor, Color32 badgeBg, Color32 labelColor, TMP_FontAsset fBold, TMP_FontAsset fSemi)
        {
            GameObject slot = CreateUIObject(name, parent);
            LayoutElement le = slot.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;

            HorizontalLayoutGroup hlg = slot.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            GameObject iconBox = CreateUIObject("IconBadge", slot.transform);
            iconBox.GetComponent<RectTransform>().sizeDelta = new Vector2(36f, 36f);
            Image iconBg = iconBox.AddComponent<Image>();
            iconBg.color = badgeBg;
            AddOutline(iconBox, accentColor, 1f);

            TextMeshProUGUI iconTmp = CreateTMP("Symbol", iconBox.transform, symbol, 18f, FontStyles.Bold, accentColor, TextAlignmentOptions.Center, fBold);
            StretchFull(iconTmp.rectTransform);

            GameObject textCol = CreateUIObject("Texts", slot.transform);
            textCol.GetComponent<RectTransform>().sizeDelta = new Vector2(84f, 44f);
            VerticalLayoutGroup vlg = textCol.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 1f;
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            TextMeshProUGUI valueTmp = CreateTMP("Value", textCol.transform, initialVal, 22f, FontStyles.Bold, ColOnSurface, TextAlignmentOptions.Left, fBold);
            TextMeshProUGUI labelTmp = CreateTMP("Label", textCol.transform, label, 10f, FontStyles.Bold, labelColor, TextAlignmentOptions.Left, fSemi);
            labelTmp.characterSpacing = 6f;

            return valueTmp;
        }

        // =========================================================================
        // 2. PAINEL DE RESUMO DA EXPEDIÇÃO (TourSummaryUI — 860x580)
        // =========================================================================
        private static TourSummaryUI BuildSummaryPanel(Transform canvasRoot, RectTransform refRect, TMP_FontAsset fBold, TMP_FontAsset fSemi, TMP_FontAsset fReg)
        {
            Transform existing = canvasRoot.Find("TourSummaryPanel");
            if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

            GameObject root = CreateUIObject("TourSummaryPanel", canvasRoot);
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = refRect.anchoredPosition;
            rt.sizeDelta = new Vector2(860f, 580f);

            Image bg = root.AddComponent<Image>();
            bg.color = ColSurface;
            AddOutline(root, ColBorderGlass, 2f);

            VerticalLayoutGroup mainVlg = root.AddComponent<VerticalLayoutGroup>();
            mainVlg.padding = new RectOffset(32, 32, 26, 26);
            mainVlg.spacing = 16f;
            mainVlg.childAlignment = TextAnchor.UpperCenter;
            mainVlg.childControlWidth = true;
            mainVlg.childControlHeight = true;
            mainVlg.childForceExpandWidth = true;
            mainVlg.childForceExpandHeight = false;

            // --- CABEÇALHO ---
            GameObject header = CreateUIObject("Header", root.transform);
            header.AddComponent<LayoutElement>().preferredHeight = 64f;
            HorizontalLayoutGroup headerHlg = header.AddComponent<HorizontalLayoutGroup>();
            headerHlg.childAlignment = TextAnchor.MiddleLeft;
            headerHlg.childControlWidth = true;
            headerHlg.childControlHeight = true;
            headerHlg.childForceExpandWidth = false;

            GameObject titleBox = CreateUIObject("TitleBlock", header.transform);
            titleBox.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup titleVlg = titleBox.AddComponent<VerticalLayoutGroup>();
            titleVlg.spacing = 4f;
            titleVlg.childControlWidth = true;
            titleVlg.childControlHeight = true;

            TextMeshProUGUI subTag = CreateTMP("SubTag", titleBox.transform, "● TOUR CONCLUÍDO", 12f, FontStyles.Bold, ColSecondary, TextAlignmentOptions.Left, fSemi);
            subTag.characterSpacing = 8f;
            TextMeshProUGUI titleTmp = CreateTMP("TitleText", titleBox.transform, "RESUMO DA EXPEDIÇÃO", 28f, FontStyles.Bold, ColOnSurface, TextAlignmentOptions.Left, fBold);

            GameObject rankBadge = CreateUIObject("RankBadge", header.transform);
            LayoutElement rankLe = rankBadge.AddComponent<LayoutElement>();
            rankLe.preferredWidth = 250f;
            rankLe.preferredHeight = 44f;
            Image rankBg = rankBadge.AddComponent<Image>();
            rankBg.color = ColPrimaryBadgeBg;
            AddOutline(rankBadge, ColPrimary, 1.5f);

            TextMeshProUGUI rankTmp = CreateTMP("RankBadgeText", rankBadge.transform, "★ Mestre do Patrimônio", 15f, FontStyles.Bold, ColPrimary, TextAlignmentOptions.Center, fSemi);
            StretchFull(rankTmp.rectTransform);

            CreateHorizontalDivider(root.transform);

            // --- LINHA 1: PLACAR GERAL (3 CARDS) ---
            GameObject row1 = CreateRow("Row_ScoreCards", root.transform, 96f, 16f);
            TextMeshProUGUI totalHitsTmp = CreateMetricCard(row1.transform, "Card_Acertos", "✓", "5", "ACERTOS TOTAIS", ColSuccess, ColSuccessSoft, fBold, fSemi);
            TextMeshProUGUI totalErrorsTmp = CreateMetricCard(row1.transform, "Card_Erros", "✕", "2", "ERROS TOTAIS", ColError, ColErrorSoft, fBold, fSemi);
            TextMeshProUGUI firstTryTmp = CreateMetricCard(row1.transform, "Card_DePrimeira", "⚡", "4 / 5", "ACERTO DE PRIMEIRA", ColPrimary, ColPrimaryBadgeBg, fBold, fSemi);

            // --- LINHA 2: DESTAQUES DAS PERGUNTAS (2 CARDS) ---
            GameObject row2 = CreateRow("Row_QuestionHighlights", root.transform, 128f, 16f);
            TextMeshProUGUI firstTryHighlightTmp = CreateHighlightCard(
                row2.transform, "Card_AcertoPrimeira", "✓ MANDOU BEM DE PRIMEIRA",
                "Qual é a relevância histórica deste monumento?", ColSuccess, ColSuccessSoft, fSemi, fReg);

            TextMeshProUGUI mostMissedTmp = CreateHighlightCard(
                row2.transform, "Card_MaisErrou", "! PERGUNTA QUE MAIS ERROU",
                "Em que século foi fundada a Paróquia São Sebastião?", ColError, new Color32(204, 51, 26, 190), fSemi, fReg);

            // --- LINHA 3: GAMIFICAÇÃO EXTRA (3 MINI-CARDS) ---
            GameObject row3 = CreateRow("Row_ExtraGamification", root.transform, 68f, 12f);
            TextMeshProUGUI streakTmp = CreateMiniStatCard(row3.transform, "Mini_Sequencia", "🔥", "SEQUÊNCIA MÁXIMA", "3x seguidos", ColPrimary, fBold, fSemi);
            TextMeshProUGUI hotspotsTmp = CreateMiniStatCard(row3.transform, "Mini_Curiosidade", "◉", "CURIOSIDADE", "4 / 5 pontos explorados", ColSecondary, fBold, fSemi);
            TextMeshProUGUI timeTmp = CreateMiniStatCard(row3.transform, "Mini_Tempo", "◷", "TEMPO DE EXPLORAÇÃO", "06:42", ColOnSurfaceVariant, fBold, fSemi);

            CreateHorizontalDivider(root.transform);

            // --- RODAPÉ ---
            GameObject footer = CreateUIObject("Footer", root.transform);
            footer.AddComponent<LayoutElement>().preferredHeight = 54f;
            HorizontalLayoutGroup footerHlg = footer.AddComponent<HorizontalLayoutGroup>();
            footerHlg.childAlignment = TextAnchor.MiddleLeft;
            footerHlg.childControlWidth = true;
            footerHlg.childControlHeight = true;
            footerHlg.childForceExpandWidth = false;

            TextMeshProUGUI footerNote = CreateTMP("FooterNote", footer.transform, "Progresso registrado na sessão atual do OdisseiaVR.", 14f, FontStyles.Normal, ColOnSurfaceVariant, TextAlignmentOptions.Left, fReg);
            footerNote.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            GameObject btnObj = CreateUIObject("Btn_VoltarLobby", footer.transform);
            LayoutElement btnLe = btnObj.AddComponent<LayoutElement>();
            btnLe.preferredWidth = 240f;
            btnLe.preferredHeight = 50f;

            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.color = Color.white;
            AddOutline(btnObj, new Color32(255, 235, 160, 120), 1.5f);

            Button lobbyBtn = btnObj.AddComponent<Button>();
            lobbyBtn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = lobbyBtn.colors;
            cb.normalColor = ColPrimary;
            cb.highlightedColor = new Color32(255, 204, 85, 255);
            cb.pressedColor = new Color32(205, 145, 28, 255);
            cb.selectedColor = ColPrimary;
            lobbyBtn.colors = cb;

            TextMeshProUGUI btnTmp = CreateTMP("BtnText", btnObj.transform, "⌂  VOLTAR AO LOBBY", 17f, FontStyles.Bold, ColOnPrimary, TextAlignmentOptions.Center, fBold);
            StretchFull(btnTmp.rectTransform);

            TourSummaryUI summaryComponent = root.AddComponent<TourSummaryUI>();
            SerializedObject so = new SerializedObject(summaryComponent);
            so.FindProperty("titleText").objectReferenceValue = titleTmp;
            so.FindProperty("rankBadgeText").objectReferenceValue = rankTmp;
            so.FindProperty("totalHitsText").objectReferenceValue = totalHitsTmp;
            so.FindProperty("totalErrorsText").objectReferenceValue = totalErrorsTmp;
            so.FindProperty("firstTryText").objectReferenceValue = firstTryTmp;
            so.FindProperty("mostMissedQuestionText").objectReferenceValue = mostMissedTmp;
            so.FindProperty("firstTryHighlightText").objectReferenceValue = firstTryHighlightTmp;
            so.FindProperty("bestStreakText").objectReferenceValue = streakTmp;
            so.FindProperty("hotspotsExploredText").objectReferenceValue = hotspotsTmp;
            so.FindProperty("explorationTimeText").objectReferenceValue = timeTmp;
            so.FindProperty("returnLobbyButton").objectReferenceValue = lobbyBtn;
            so.ApplyModifiedProperties();

            root.SetActive(false);
            return summaryComponent;
        }

        // =========================================================================
        // HELPERS DE CONSTRUÇÃO DE CARDS E ELEMENTOS
        // =========================================================================
        private static TextMeshProUGUI CreateMetricCard(
            Transform parent, string name, string icon, string val, string label,
            Color32 accent, Color32 iconBgColor, TMP_FontAsset fBold, TMP_FontAsset fSemi)
        {
            GameObject card = CreateUIObject(name, parent);
            card.AddComponent<LayoutElement>().flexibleWidth = 1f;
            card.AddComponent<Image>().color = ColSurfaceVariant;
            AddOutline(card, ColBorderGlass, 1f);

            HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(18, 18, 14, 14);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            GameObject badge = CreateUIObject("IconBox", card.transform);
            badge.GetComponent<RectTransform>().sizeDelta = new Vector2(46f, 46f);
            badge.AddComponent<Image>().color = iconBgColor;
            AddOutline(badge, accent, 1.2f);
            TextMeshProUGUI iconTmp = CreateTMP("Icon", badge.transform, icon, 22f, FontStyles.Bold, accent, TextAlignmentOptions.Center, fBold);
            StretchFull(iconTmp.rectTransform);

            GameObject col = CreateUIObject("TextCol", card.transform);
            col.GetComponent<RectTransform>().sizeDelta = new Vector2(165f, 60f);
            VerticalLayoutGroup vlg = col.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            TextMeshProUGUI valTmp = CreateTMP("ValueText", col.transform, val, 30f, FontStyles.Bold, ColOnSurface, TextAlignmentOptions.Left, fBold);
            TextMeshProUGUI lblTmp = CreateTMP("LabelText", col.transform, label, 11f, FontStyles.Bold, ColOnSurfaceVariant, TextAlignmentOptions.Left, fSemi);
            lblTmp.characterSpacing = 5f;

            return valTmp;
        }

        private static TextMeshProUGUI CreateHighlightCard(
            Transform parent, string name, string pillLabel, string sampleQuestion,
            Color32 accentBorder, Color32 pillBgColor, TMP_FontAsset fSemi, TMP_FontAsset fReg)
        {
            GameObject card = CreateUIObject(name, parent);
            card.AddComponent<LayoutElement>().flexibleWidth = 1f;
            card.AddComponent<Image>().color = ColSurfaceVariant;
            AddOutline(card, ColBorderGlass, 1f);

            GameObject stripe = CreateUIObject("LeftAccentStripe", card.transform);
            RectTransform srt = stripe.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(0f, 1f);
            srt.pivot = new Vector2(0f, 0.5f);
            srt.anchoredPosition = Vector2.zero;
            srt.sizeDelta = new Vector2(5f, 0f);
            stripe.AddComponent<Image>().color = accentBorder;

            GameObject content = CreateUIObject("Content", card.transform);
            StretchFull(content.GetComponent<RectTransform>());
            VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 16, 14, 14);
            vlg.spacing = 10f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            GameObject pill = CreateUIObject("StatusPill", content.transform);
            LayoutElement pillLe = pill.AddComponent<LayoutElement>();
            pillLe.preferredWidth = 250f;
            pillLe.preferredHeight = 24f;
            pill.AddComponent<Image>().color = pillBgColor;
            AddOutline(pill, accentBorder, 1f);

            TextMeshProUGUI pillTmp = CreateTMP("PillText", pill.transform, pillLabel, 11f, FontStyles.Bold, ColOnSurface, TextAlignmentOptions.Center, fSemi);
            pillTmp.characterSpacing = 4f;
            StretchFull(pillTmp.rectTransform);

            TextMeshProUGUI questionTmp = CreateTMP("QuestionText", content.transform, sampleQuestion, 15f, FontStyles.Normal, ColOnSurface, TextAlignmentOptions.TopLeft, fReg);
            questionTmp.textWrappingMode = TextWrappingModes.Normal;
            questionTmp.gameObject.AddComponent<LayoutElement>().preferredWidth = 350f;

            return questionTmp;
        }

        private static TextMeshProUGUI CreateMiniStatCard(
            Transform parent, string name, string icon, string label, string value,
            Color32 iconColor, TMP_FontAsset fBold, TMP_FontAsset fSemi)
        {
            GameObject card = CreateUIObject(name, parent);
            card.AddComponent<LayoutElement>().flexibleWidth = 1f;
            card.AddComponent<Image>().color = ColSurfaceSoft;
            AddOutline(card, ColBorderGlass, 1f);

            HorizontalLayoutGroup hlg = card.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 10, 10);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            TextMeshProUGUI iconTmp = CreateTMP("Icon", card.transform, icon, 20f, FontStyles.Bold, iconColor, TextAlignmentOptions.Center, fBold);
            iconTmp.rectTransform.sizeDelta = new Vector2(26f, 26f);

            GameObject col = CreateUIObject("Texts", card.transform);
            col.GetComponent<RectTransform>().sizeDelta = new Vector2(195f, 42f);
            VerticalLayoutGroup vlg = col.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 2f;
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            TextMeshProUGUI lblTmp = CreateTMP("Label", col.transform, label, 10f, FontStyles.Bold, ColOnSurfaceVariant, TextAlignmentOptions.Left, fSemi);
            lblTmp.characterSpacing = 4f;
            TextMeshProUGUI valTmp = CreateTMP("ValueText", col.transform, value, 15f, FontStyles.Bold, ColOnSurface, TextAlignmentOptions.Left, fBold);

            return valTmp;
        }

        private static GameObject CreateRow(string name, Transform parent, float height, float spacing)
        {
            GameObject row = CreateUIObject(name, parent);
            row.AddComponent<LayoutElement>().preferredHeight = height;
            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            return row;
        }

        private static void CreateVerticalDivider(Transform parent, float height)
        {
            GameObject div = CreateUIObject("Divider", parent);
            LayoutElement le = div.AddComponent<LayoutElement>();
            le.preferredWidth = 1.5f;
            le.preferredHeight = height;
            div.AddComponent<Image>().color = ColDivider;
        }

        private static void CreateHorizontalDivider(Transform parent)
        {
            GameObject div = CreateUIObject("HorizontalDivider", parent);
            div.AddComponent<LayoutElement>().preferredHeight = 1.5f;
            div.AddComponent<Image>().color = ColDivider;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(obj, "Create " + name);
            obj.transform.SetParent(parent, false);
            return obj;
        }

        private static TextMeshProUGUI CreateTMP(
            string name, Transform parent, string text, float size, FontStyles style,
            Color32 color, TextAlignmentOptions align, TMP_FontAsset font)
        {
            GameObject obj = CreateUIObject(name, parent);
            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void AddOutline(GameObject target, Color32 color, float thickness)
        {
            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(thickness, -thickness);
        }

        private static T FindFirst<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
#else
            return Object.FindObjectOfType<T>(true);
#endif
        }

        private static T[] FindAll<T>() where T : Object
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<T>(true);
#endif
        }
    }
}