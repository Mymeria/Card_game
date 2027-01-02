using BG_Games.Card_Game_Core.Cards.Info;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;

[CustomEditor(typeof(CartaBase), true)]
public class EditorPirata : Editor
{
    private Texture2D imagen;

    private void LimpiarVista()
    {
        if (imagen) DestroyImmediate(imagen);
    }

    protected void OnDisable() => LimpiarVista();
    protected void OnProjectChange() => LimpiarVista();
    public override bool HasPreviewGUI() => !Application.isPlaying;

    public override void OnPreviewGUI(Rect area, GUIStyle fondo)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (!imagen)
        {
            var render = new PreviewRenderUtility();
            try
            {
                render.BeginStaticPreview(new Rect(0,0,300,456));
                var raiz = new GameObject("Vista previa",typeof(RectTransform),typeof(Canvas));
                render.AddSingleGO(raiz);
                var cam = render.camera;
                cam.orthographic = true;
                cam.orthographicSize = 228;
                cam.transform.position = Vector3.back*10;
                var lienzo = raiz.GetComponent<Canvas>();
                lienzo.renderMode = RenderMode.WorldSpace;
                lienzo.worldCamera = cam;
                var rect = (RectTransform)raiz.transform;
                rect.sizeDelta = new Vector2(300,456);
                Barco.VistaCarta.Crear(rect,(DeckCardInfo)target);
                Canvas.ForceUpdateCanvases();
                render.Render(true);
                imagen = render.EndStaticPreview();
            }
            finally { render.Cleanup(); }
        }
        if (imagen) GUI.DrawTexture(area,imagen,ScaleMode.ScaleToFit);
    }

    private SerializedProperty Campo(string nombre) =>
        serializedObject.FindProperty($"<{nombre}>k__BackingField");

    private void Mostrar(string nombre, string etiqueta) =>
        EditorGUILayout.PropertyField(Campo(nombre), new GUIContent(etiqueta));

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var carta = (DeckCardInfo)target;
        EditorGUILayout.LabelField("Carta pirata", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("nombre"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("descripcion"), new GUIContent("Descripción"));
        string claves = carta is CartaCriatura ? "{ataque}, {vida}, {coste}" : carta is CartaAtaque ? "{daño}" : carta is CartaManaNormal
            ? "{mana}" : "{dado}, {min}, {max}, {bonus}";
        EditorGUILayout.HelpBox("Valores automáticos en la descripción: " + claves, MessageType.None);
        Mostrar("Image", "Arte");
        Mostrar("Cost", "Coste de maná");
        Campo("Cost").intValue = Mathf.Max(0, Campo("Cost").intValue);
        EditorGUILayout.Space();
        if (carta is CartaManaNormal) Mostrar("ManaGenerado", "Maná por turno");
        if (carta is CartaManaArriesgado)
        {
            Mostrar("Dado", "Tipo de dado");
            Mostrar("ModificadorDado", "Modificador");
            Mostrar("ManaMinimo", "Maná mínimo");
            Mostrar("ManaMaximo", "Maná máximo");
            EditorGUILayout.HelpBox("Una tirada por turno. Se suma el modificador y se limita el resultado al intervalo.", MessageType.Info);
        }
        if (carta is CartaAtaque)
        {
            Mostrar("DanoAtaque", "Daño de ataque");
            Mostrar("Objetivo", "Objetivo");
        }
        EditorGUILayout.Space();
        Mostrar("Rarity", "Rareza");
        Mostrar("Hero", "Héroe (vacío = todos)");
        Mostrar("GoldPrice", "Oro (0 = disponible)");
        Campo("GoldPrice").intValue = Mathf.Max(0, Campo("GoldPrice").intValue);
        if (carta is CartaCriatura)
        {
            Mostrar("DP", "Ataque");
            Mostrar("HP", "Vida");
            Campo("DP").intValue = Mathf.Max(0, Campo("DP").intValue);
            Campo("HP").intValue = Mathf.Max(1, Campo("HP").intValue);
            var logica = Campo("LogicFactory");
            if (!logica.objectReferenceValue)
                logica.objectReferenceValue = AssetDatabase.LoadAssetAtPath<BG_Games.Card_Game_Core.Cards.UnitLogic.Basic.UnitLogicFactory>(
                    AssetDatabase.GUIDToAssetPath("58d13aee5df7e1a49b48882496eee93c"));
            Mostrar("LogicFactory", "Comportamiento");
        }
        else
        {
            Mostrar("SFX", "Sonido");
            var animar = serializedObject.FindProperty("tieneAnimacion");
            EditorGUILayout.PropertyField(animar, new GUIContent("Tiene animación"));
            if (animar.boolValue)
                EditorGUILayout.PropertyField(serializedObject.FindProperty("referenciaAnimacion"), new GUIContent("Prefab con Animator"));
        }
        Campo("Race").intValue = (int)CardRace.Neutral;
        string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(carta));
        Campo("Id").stringValue = guid;
        if (serializedObject.ApplyModifiedProperties()) LimpiarVista();
        EditorGUILayout.LabelField("Texto final", carta.DescripcionVisible, EditorStyles.wordWrappedLabel);
        if (GUILayout.Button("Editar plantilla y marcos"))
            AssetDatabase.OpenAsset(Resources.Load<GameObject>(Barco.VistaCarta.Plantilla(carta)));

        var settings = AddressableAssetSettingsDefaultObject.Settings;
        var grupo = settings?.FindGroup("Neutral Cards");
        if (grupo == null || string.IsNullOrEmpty(guid))
        {
            EditorGUILayout.HelpBox("Se necesita el grupo Neutral Cards y una carta guardada.", MessageType.Error);
            return;
        }
        var entrada = settings.FindAssetEntry(guid);
        if (entrada != null && entrada.address == guid && entrada.labels.Contains("card"))
            EditorGUILayout.HelpBox("En la colección. Los cambios se guardan en esta carta.", MessageType.Info);
        else if (GUILayout.Button("Añadir a la colección"))
        {
            entrada = settings.CreateOrMoveEntry(guid, grupo);
            entrada.address = guid;
            entrada.SetLabel("card", true, true);
            entrada.SetLabel("neutral", true, true);
            EditorUtility.SetDirty(carta);
            AssetDatabase.SaveAssets();
        }
    }
}

[CustomEditor(typeof(CartaCriatura))]
public sealed class EditorCriatura : EditorPirata { }
