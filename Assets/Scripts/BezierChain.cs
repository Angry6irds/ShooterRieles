
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;

public class BezierChain : MonoBehaviour
{
    [Header("Configuración de Guardado")]
    [Tooltip("Nombre del archivo (sin .json). Cambia esto para guardar rutas diferentes.")]
    public string routeName = "Ruta_01";
    [Tooltip("Si es true, guardará automáticamente al detener el juego.")]
    public bool autoSaveOnStop = true;

    [Header("Configuración Bezier")]
    public int numLinks = 3;
    public int linkControlPoints = 4;

    public static List<List<Transform>> controlPoints = new List<List<Transform>>();
    public GameObject controlPointPrefab;
    public GameObject bezierLinkPrefab;

    private List<List<Vector3>> previousPositions = new List<List<Vector3>>();

    [System.Serializable]
    public class Vector3Data
    {
        public float x, y, z;
        public Vector3Data(Vector3 v) { x = v.x; y = v.y; z = v.z; }
        public Vector3 ToVector3() { return new Vector3(x, y, z); }
    }

    [System.Serializable]
    public class TrackData
    {
        public List<Vector3Data> savedPoints = new List<Vector3Data>();
    }

    void Awake()
    {
        if (Application.isPlaying)
        {
            if (transform.Find("ControlPoints") != null && transform.Find("ControlPoints").childCount > 0)
            {
                RegisterExistingPoints();
            }
            else
            {
                CreateControlPoints();
            }
        }
    }

    private void Start()
    {
        var existingLinks = GetComponentsInChildren<BezierLink>();
        foreach (var link in existingLinks)
        {
            if (Application.isPlaying) Destroy(link.gameObject);
            else DestroyImmediate(link.gameObject);
        }

        for (int j = 0; j < numLinks; j++)
        {
            GameObject bezierLink = Instantiate(bezierLinkPrefab, transform);
            bezierLink.GetComponent<BezierLink>().linkIndex = j;
            bezierLink.GetComponent<BezierLink>().InitCurve();
        }

        SavePositions();
    }

    void Update()
    {
        if (controlPoints == null || controlPoints.Count == 0) return;
        UpdateSharedControlPoints();
        SavePositions();
    }

    void UpdateSharedControlPoints()
    {
        if (controlPoints.Count <= 1 || controlPoints[0].Count == 0) return;

        int n = controlPoints[0].Count - 1;
        for (int j = 0; j < numLinks - 1; j++)
        {
            if (controlPoints.Count <= j + 1) break;

            if (controlPoints[j + 1][0].position != previousPositions[j + 1][0] || controlPoints[j + 1][1].position != previousPositions[j + 1][1])
                controlPoints[j][n - 1].position = 2 * controlPoints[j + 1][0].position - controlPoints[j + 1][1].position;

            if (controlPoints[j][n].position != previousPositions[j][n] || controlPoints[j][n - 1].position != previousPositions[j][n - 1])
                controlPoints[j + 1][1].position = 2 * controlPoints[j][n].position - controlPoints[j][n - 1].position;

            if (n >= 2)
            {
                if (controlPoints[j + 1][0].position != previousPositions[j + 1][0] || controlPoints[j + 1][1].position != previousPositions[j + 1][1] || controlPoints[j + 1][2].position != previousPositions[j + 1][2])
                    controlPoints[j][n - 2].position = 4 * (controlPoints[j + 1][0].position - controlPoints[j + 1][1].position) + controlPoints[j + 1][2].position;

                if (controlPoints[j][n].position != previousPositions[j][n] || controlPoints[j][n - 1].position != previousPositions[j][n - 1] || controlPoints[j][n - 2].position != previousPositions[j][n - 2])
                    controlPoints[j + 1][2].position = 4 * (controlPoints[j][n].position - controlPoints[j][n - 1].position) + controlPoints[j][n - 2].position;
            }
        }
    }

    void SavePositions()
    {
        previousPositions.Clear();
        for (int j = 0; j < numLinks; j++)
        {
            List<Vector3> points = new List<Vector3>();
            for (int i = 0; i < linkControlPoints; i++)
            {
                int childIndex = j * (linkControlPoints - 1) + i;
                Transform cpContainer = transform.Find("ControlPoints");
                if (cpContainer != null && childIndex < cpContainer.childCount)
                    points.Add(cpContainer.GetChild(childIndex).position);
            }
            previousPositions.Add(points);
        }
    }

    void CreateControlPoints()
    {
        controlPoints.Clear();
        Transform container = transform.Find("ControlPoints");

        if (container == null)
        {
            GameObject go = new GameObject("ControlPoints");
            go.transform.parent = transform;
            container = go.transform;
        }

        int controlPointsCount = numLinks * (linkControlPoints - 1) + 1;
        for (int k = 0; k < controlPointsCount; k++)
        {
            Vector3 pos = new Vector3(0, 0, 2 * k);
            Instantiate(controlPointPrefab, pos, Quaternion.identity, container);
        }
        RegisterExistingPoints();
    }

    void RegisterExistingPoints()
    {
        controlPoints.Clear();
        Transform container = transform.Find("ControlPoints");

        for (int j = 0; j < numLinks; j++)
        {
            List<Transform> points = new List<Transform>();
            Color randomColor = new Color(Random.value, Random.value, Random.value);
            for (int i = 0; i < linkControlPoints; i++)
            {
                int childIndex = j * (linkControlPoints - 1) + i;
                if (container != null && childIndex < container.childCount)
                {
                    Transform p = container.GetChild(childIndex);
                    points.Add(p);
                    if (p.GetComponent<MeshRenderer>())
                        p.GetComponent<MeshRenderer>().material.color = randomColor;
                }
            }
            controlPoints.Add(points);
        }
    }

    void OnDisable()
    {
        if (Application.isPlaying && autoSaveOnStop)
        {
            SaveToJSON();
        }
    }

    [ContextMenu("Guardar Ruta (Sobrescribe)")]
    public void SaveToJSON()
    {
        TrackData data = new TrackData();
        Transform container = transform.Find("ControlPoints");

        if (container != null)
        {
            foreach (Transform child in container)
            {
                data.savedPoints.Add(new Vector3Data(child.position));
            }

            string fileName = string.IsNullOrEmpty(routeName) ? "DefaultRoute" : routeName;
            string path = Path.Combine(Application.persistentDataPath, fileName + ".json");

            File.WriteAllText(path, JsonUtility.ToJson(data, true));
            Debug.Log($"Ruta guardada exitosamente en: {fileName}");
        }
    }

    [ContextMenu("Cargar Ruta (Desde nombre)")]
    public void LoadFromJSON()
    {
        string fileName = string.IsNullOrEmpty(routeName) ? "DefaultRoute" : routeName;
        string path = Path.Combine(Application.persistentDataPath, fileName + ".json");

        if (File.Exists(path))
        {
            string json = File.ReadAllText(path);
            TrackData data = JsonUtility.FromJson<TrackData>(json);
            Transform container = transform.Find("ControlPoints");

            if (container != null)
            {
                int count = Mathf.Min(data.savedPoints.Count, container.childCount);
                for (int i = 0; i < count; i++)
                {
#if UNITY_EDITOR
                    UnityEditor.Undo.RecordObject(container.GetChild(i), "Cargar Puntos");
#endif
                    container.GetChild(i).position = data.savedPoints[i].ToVector3();
                }
                Debug.Log($"Ruta cargada: {fileName}");
            }
        }
        else
        {
            Debug.LogError($"No se encontró el archivo: {fileName}.json. Revisa el nombre en el Inspector.");
        }
    }
}