using BG_Games.Card_Game_Core.Cards.Info;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;

[CustomEditor(typeof(CartaBase), true)]
public sealed class EditorPirata : Editor
{
    private SerializedProperty Campo(string nombre) =>
        serializedObject.FindProperty($"<{nombre}>k__BackingField");

    private void Mostrar(string nombre, string etiqueta) =>
        EditorGUILayout.PropertyField(Campo(nombre), new GUIContent(etiqueta));

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var carta = (CartaBase)target;
        EditorGUILayout.LabelField("Carta pirata", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("nombre"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("descripcion"), new GUIContent("Descripción"));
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
        Mostrar("SFX", "Sonido");
        var animar = serializedObject.FindProperty("tieneAnimacion");
        EditorGUILayout.PropertyField(animar, new GUIContent("Tiene animación"));
        if (animar.boolValue)
            EditorGUILayout.PropertyField(serializedObject.FindProperty("referenciaAnimacion"), new GUIContent("Prefab con Animator"));
        Campo("Race").intValue = (int)CardRace.Neutral;
        string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(carta));
        Campo("Id").stringValue = guid;
        serializedObject.ApplyModifiedProperties();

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
