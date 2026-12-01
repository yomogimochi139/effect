using System.Collections;
using UnityEngine;
using UnityEngine.Pool;

public class ScoreEffectManager : MonoBehaviour
{
    // プールする楽譜1枚ぶん
    private class ScoreInstance
    {
        public GameObject go;
        public Material mat;
    }

    [Header("楽譜画像(3枚)")]
    [SerializeField] private Texture2D[] scoreTextures;
    [SerializeField] private Shader revealShader;      // Custom/ScoreReveal
    [SerializeField] private Color color = Color.white;

    [Header("楽譜の表示設定")]
    [SerializeField] private float width = 4f;
    [SerializeField] private float revealTime = 0.6f;
    [SerializeField] private float holdTime = 1.0f;
    [SerializeField] private float fadeTime = 0.5f;
    [SerializeField] private float floatUp = 0.5f;
    [SerializeField] private Vector2 randomOffset = new Vector2(0.8f, 0.5f); // 連打時のズレ幅
    [SerializeField] private int maxPoolSize = 20;

    [Header("音符パーティクル")]
    [SerializeField] private ParticleSystem notesParticle;
    [SerializeField] private int notesPerPress = 6;
    [SerializeField] private Vector2 notesSpread = new Vector2(1.5f, 0.3f);  // 出現位置のばらつき
    [SerializeField] private Vector2 notesSpeedY = new Vector2(1.5f, 3.5f);  // 上方向の速さ
    [SerializeField] private float notesSpeedX = 1.5f;                       // 横方向の速さ(±)

    private ObjectPool<ScoreInstance> pool;

    void Awake()
    {
        pool = new ObjectPool<ScoreInstance>(
            createFunc: CreateInstance,
            actionOnGet: i => i.go.SetActive(true),
            actionOnRelease: i => i.go.SetActive(false),
            actionOnDestroy: i => { Destroy(i.mat); Destroy(i.go); },
            collectionCheck: false,
            defaultCapacity: 5,
            maxSize: maxPoolSize);
    }

    private ScoreInstance CreateInstance()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "ScoreQuad";
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, false);

        var mat = new Material(revealShader);
        go.GetComponent<MeshRenderer>().material = mat;
        go.SetActive(false);

        return new ScoreInstance { go = go, mat = mat };
    }

    // ボタンのOnClickから呼ぶ
    public void Play()
    {
        Vector3 center = transform.position;

        // 楽譜(連打で重なる)
        var inst = pool.Get();
        StartCoroutine(ScoreRoutine(inst, center));

        // 音符
        EmitNotes(center);
    }

    private IEnumerator ScoreRoutine(ScoreInstance inst, Vector3 center)
    {
        var tex = scoreTextures[Random.Range(0, scoreTextures.Length)];
        inst.mat.SetTexture("_MainTex", tex);
        inst.mat.SetColor("_Color", color);
        inst.mat.SetFloat("_Alpha", 1f);
        inst.mat.SetFloat("_Reveal", 0f);

        float aspect = (float)tex.height / tex.width;
        var t = inst.go.transform;
        t.localScale = new Vector3(width, width * aspect, 1f);

        // ランダムにずらして配置
        Vector3 offset = new Vector3(
            Random.Range(-randomOffset.x, randomOffset.x),
            Random.Range(-randomOffset.y, randomOffset.y),
            0f);
        Vector3 startPos = center + offset;
        t.position = startPos;

        if (Camera.main != null)
            t.rotation = Quaternion.LookRotation(t.position - Camera.main.transform.position);

        // 1) 左から右へ現れる
        for (float time = 0; time < revealTime; time += Time.deltaTime)
        {
            inst.mat.SetFloat("_Reveal", time / revealTime);
            yield return null;
        }
        inst.mat.SetFloat("_Reveal", 1.05f);

        // 2) 表示を保つ
        yield return new WaitForSeconds(holdTime);

        // 3) 上昇しながらフェードアウト
        for (float time = 0; time < fadeTime; time += Time.deltaTime)
        {
            float k = time / fadeTime;
            inst.mat.SetFloat("_Alpha", 1f - k);
            t.position = startPos + Vector3.up * (floatUp * k);
            yield return null;
        }

        pool.Release(inst);
    }

    private void EmitNotes(Vector3 center)
    {
        if (notesParticle == null) return;

        var ep = new ParticleSystem.EmitParams();
        for (int i = 0; i < notesPerPress; i++)
        {
            ep.position = center + new Vector3(
                Random.Range(-notesSpread.x, notesSpread.x),
                Random.Range(-notesSpread.y, notesSpread.y),
                0f);
            ep.velocity = new Vector3(
                Random.Range(-notesSpeedX, notesSpeedX),
                Random.Range(notesSpeedY.x, notesSpeedY.y),
                0f);
            notesParticle.Emit(ep, 1);
        }
    }
}
