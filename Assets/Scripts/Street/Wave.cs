using UnityEngine;

/// 깃발 천이 바람에 물결친다. 깃대 쪽은 고정
public class Wave : MonoBehaviour
{
    Mesh m; Vector3[] rest, now; float seed;
    void Start() { var f = GetComponent<MeshFilter>(); m = Instantiate(f.sharedMesh); f.mesh = m; rest = m.vertices; now = new Vector3[rest.Length]; seed = Random.value * 10; }
    void Update()
    {
        float t = Time.time * 3.2f + seed, w = rest.Length > 0 ? rest[rest.Length - 1].x : 1;
        for (int i = 0; i < rest.Length; i++) { var p = rest[i]; float k = p.x / w; now[i] = new Vector3(p.x * (1 - .06f * k), p.y - .05f * k * k, Mathf.Sin(t - p.x * 7 + p.y * 2) * .07f * k); }
        m.vertices = now; m.RecalculateNormals();
    }
}
