using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Collections;
using Unity.Jobs;
using Unity.Burst;

namespace AR.TattooPreview
{
    public class WhiteToAlphaProcessor : MonoBehaviour
    {
        [Header("Configuración de Procesamiento (Color Keying)")]
        [Tooltip("Define cuán blanco debe ser un píxel para volverse transparente (0 = Todos transparentes, 1 = Solo blanco puro).")]
        [Range(0f, 1f)]
        public float whiteThreshold = 0.90f;

        [Tooltip("Rango de difuminado o anti-aliasing. Evita píxeles mordidos (recorte duro) alrededor del delineado del tatuaje.")]
        [Range(0f, 0.5f)]
        public float feathering = 0.15f;

        [Header("Optimización de Cache")]
        [Tooltip("Máximo número de texturas procesadas a guardar en cache.")]
        public int maxCacheSize = 20;

        [Tooltip("Si es true, el cache se limpia automáticamente al cambiar de escena.")]
        public bool clearCacheOnSceneChange = true;

        private static Dictionary<int, Texture2D> processedCache = new Dictionary<int, Texture2D>();
        private static int cacheHits = 0;
        private static int cacheMisses = 0;

        public static int CacheHits => cacheHits;
        public static int CacheMisses => cacheMisses;
        public static int CacheSize => processedCache.Count;

        private void Start()
        {
            if (clearCacheOnSceneChange)
            {
                UnityEngine.SceneManagement.SceneManager.activeSceneChanged += OnSceneChanged;
            }
        }

        private void OnSceneChanged(UnityEngine.SceneManagement.Scene oldScene, UnityEngine.SceneManagement.Scene newScene)
        {
            ClearCache();
        }

        public void ClearCache()
        {
            foreach (var cachedTexture in processedCache.Values)
            {
                if (cachedTexture != null)
                {
                    Destroy(cachedTexture);
                }
            }
            processedCache.Clear();
            cacheHits = 0;
            cacheMisses = 0;
            Debug.Log("[WhiteToAlphaProcessor] Cache limpiado.");
        }

        public Texture2D ProcessTexture(Texture2D sourceTex)
        {
            if (sourceTex == null) return null;

            int textureHash = GetTextureHash(sourceTex);

            if (processedCache.TryGetValue(textureHash, out Texture2D cachedResult))
            {
                cacheHits++;
                Debug.Log($"[WhiteToAlphaProcessor] Cache HIT ({cacheHits}).");
                return cachedResult;
            }

            cacheMisses++;
            Texture2D result = ProcessTextureInternal(sourceTex);

            if (processedCache.Count >= maxCacheSize)
            {
                RemoveOldestCacheEntry();
            }

            processedCache[textureHash] = result;
            Debug.Log($"[WhiteToAlphaProcessor] Cache MISS ({cacheMisses}). Textura procesada y guardada en cache.");

            return result;
        }

        public void ProcessTextureAsync(Texture2D sourceTex, Action<Texture2D> onComplete)
        {
            if (sourceTex == null)
            {
                onComplete?.Invoke(null);
                return;
            }

            int textureHash = GetTextureHash(sourceTex);

            if (processedCache.TryGetValue(textureHash, out Texture2D cachedResult))
            {
                cacheHits++;
                onComplete?.Invoke(cachedResult);
                return;
            }

            StartCoroutine(ProcessTextureCoroutine(sourceTex, textureHash, onComplete));
        }

        private System.Collections.IEnumerator ProcessTextureCoroutine(Texture2D sourceTex, int textureHash, Action<Texture2D> onComplete)
        {
            Texture2D result = null;
            bool processingComplete = false;

            JobHandle handle = ScheduleProcessJob(sourceTex, (processedResult) =>
            {
                result = processedResult;
                processingComplete = true;
            });

            while (!processingComplete)
            {
                yield return null;
            }

            if (result != null)
            {
                if (processedCache.Count >= maxCacheSize)
                {
                    RemoveOldestCacheEntry();
                }
                processedCache[textureHash] = result;
                cacheMisses++;
            }

            onComplete?.Invoke(result);
        }

        private JobHandle ScheduleProcessJob(Texture2D sourceTex, Action<Texture2D> onComplete)
        {
            if (!sourceTex.isReadable)
            {
                Debug.LogError("[WhiteToAlphaProcessor] La textura no se puede leer. Activa 'Read/Write Enabled'.");
                onComplete?.Invoke(sourceTex);
                return default;
            }

            Texture2D resultTex = new Texture2D(sourceTex.width, sourceTex.height, TextureFormat.RGBA32, false);

            NativeArray<Color32> sourceData = sourceTex.GetRawTextureData<Color32>();
            NativeArray<Color32> resultData = resultTex.GetRawTextureData<Color32>();

            byte whiteTolBytes = (byte)(255 * whiteThreshold);
            byte featherTolBytes = (byte)(255 * Mathf.Clamp01(whiteThreshold - feathering));

            ProcessWhiteToAlphaJob job = new ProcessWhiteToAlphaJob
            {
                SourceData = sourceData,
                ResultData = resultData,
                WhiteTolerance = whiteTolBytes,
                FeatherTolerance = featherTolBytes
            };

            JobHandle handle = job.Schedule(sourceData.Length, 1024);

            handle.Complete();

            resultTex.Apply(false, false);

            onComplete?.Invoke(resultTex);

            return handle;
        }

        private Texture2D ProcessTextureInternal(Texture2D sourceTex)
        {
            if (!sourceTex.isReadable)
            {
                Debug.LogError("[WhiteToAlphaProcessor] La textura no se puede leer. Selecciona el activo de imagen y activa 'Read/Write Enabled'.");
                return sourceTex;
            }

            Texture2D resultTex = new Texture2D(sourceTex.width, sourceTex.height, TextureFormat.RGBA32, false);

            NativeArray<Color32> sourceData = sourceTex.GetRawTextureData<Color32>();
            NativeArray<Color32> resultData = resultTex.GetRawTextureData<Color32>();

            byte whiteTolBytes = (byte)(255 * whiteThreshold);
            byte featherTolBytes = (byte)(255 * Mathf.Clamp01(whiteThreshold - feathering));

            ProcessWhiteToAlphaJob job = new ProcessWhiteToAlphaJob
            {
                SourceData = sourceData,
                ResultData = resultData,
                WhiteTolerance = whiteTolBytes,
                FeatherTolerance = featherTolBytes
            };

            JobHandle handle = job.Schedule(sourceData.Length, 1024);
            handle.Complete();

            resultTex.Apply(false, false);

            return resultTex;
        }

        private int GetTextureHash(Texture2D texture)
        {
            if (texture == null) return 0;

            int hash = texture.width.GetHashCode();
            hash ^= texture.height.GetHashCode();
            hash ^= whiteThreshold.GetHashCode();
            hash ^= feathering.GetHashCode();

            return hash;
        }

        private void RemoveOldestCacheEntry()
        {
            if (processedCache.Count == 0) return;

            var enumerator = processedCache.GetEnumerator();
            if (enumerator.MoveNext())
            {
                var first = enumerator.Current;
                if (first.Value != null)
                {
                    Destroy(first.Value);
                }
                processedCache.Remove(first.Key);
                Debug.Log("[WhiteToAlphaProcessor] Entrada de cache más antigua eliminada.");
            }
        }

        [BurstCompile(CompileSynchronously = true)]
        private struct ProcessWhiteToAlphaJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Color32> SourceData;
            [WriteOnly] public NativeArray<Color32> ResultData;

            public byte WhiteTolerance;
            public byte FeatherTolerance;

            public void Execute(int index)
            {
                Color32 color = SourceData[index];

                if (color.r >= WhiteTolerance && color.g >= WhiteTolerance && color.b >= WhiteTolerance)
                {
                    color.a = 0;
                }
                else if (FeatherTolerance < WhiteTolerance &&
                         color.r > FeatherTolerance && color.g > FeatherTolerance && color.b > FeatherTolerance)
                {
                    float avgLuma = (color.r + color.g + color.b) / 3f;
                    float ratio = 1f - ((avgLuma - FeatherTolerance) / (WhiteTolerance - FeatherTolerance));
                    color.a = (byte)Mathf.Clamp(Mathf.RoundToInt(255f * ratio), 0, 255);
                }
                ResultData[index] = color;
            }
        }

        private void OnDestroy()
        {
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged -= OnSceneChanged;
        }

        private void OnDisable()
        {
            ClearCache();
        }
    }

}
