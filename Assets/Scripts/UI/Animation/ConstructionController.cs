//using System.Collections;
//using System.Collections.Generic;
//using UnityEngine;

//public class ConstructionController : MonoBehaviour
//{
//    [Header("연출 설정")]
//    [SerializeField] private float startHeight = 2f;
//    [SerializeField] private float moveDuration = 0.6f;
//    [SerializeField] private float groupInterval = 0.15f;
//    [SerializeField] private float heightTolerance = 0.1f;
//    [SerializeField] private bool playOnStart = true;

//    private readonly List<BuildPart> parts = new();
//    private readonly List<List<BuildPart>> groups = new();

//    private Coroutine constructionRoutine;

//    private sealed class BuildPart
//    {
//        public Transform Transform;
//        public Vector3 FinalLocalPosition;
//        public float BottomHeight;
//    }

//    private void Awake()
//    {
//        CollectParts();
//        CreateHeightGroups();
//    }

//    private void Start()
//    {
//        if (playOnStart)
//        {
//            PlayConstruction();
//        }
//    }

//    [ContextMenu("Play Construction")]
//    public void PlayConstruction()
//    {
//        if (constructionRoutine != null)
//        {
//            StopCoroutine(constructionRoutine);
//        }

//        constructionRoutine = StartCoroutine(ConstructionSequence());
//    }

//    [ContextMenu("Show Completed")]
//    public void ShowCompleted()
//    {
//        StopCurrentRoutine();

//        foreach (BuildPart part in parts)
//        {
//            part.Transform.gameObject.SetActive(true);
//            part.Transform.localPosition = part.FinalLocalPosition;
//        }
//    }

//    private void CollectParts()
//    {
//        parts.Clear();

//        foreach (Transform child in transform)
//        {
//            Renderer childRenderer = child.GetComponentInChildren<Renderer>();

//            if (childRenderer == null)
//            {
//                continue;
//            }

//            parts.Add(new BuildPart
//            {
//                Transform = child,
//                FinalLocalPosition = child.localPosition,
//                BottomHeight = childRenderer.bounds.min.y
//            });
//        }

//        parts.Sort((a, b) => a.BottomHeight.CompareTo(b.BottomHeight));
//    }

//    private void CreateHeightGroups()
//    {
//        groups.Clear();

//        foreach (BuildPart part in parts)
//        {
//            if (groups.Count == 0)
//            {
//                groups.Add(new List<BuildPart> { part });
//                continue;
//            }

//            List<BuildPart> lastGroup = groups[groups.Count - 1];
//            float groupHeight = lastGroup[0].BottomHeight;

//            if (Mathf.Abs(part.BottomHeight - groupHeight) <= heightTolerance)
//            {
//                lastGroup.Add(part);
//            }
//            else
//            {
//                groups.Add(new List<BuildPart> { part });
//            }
//        }
//    }

//    private IEnumerator ConstructionSequence()
//    {
//        ResetParts();

//        foreach (List<BuildPart> group in groups)
//        {
//            foreach (BuildPart part in group)
//            {
//                part.Transform.gameObject.SetActive(true);
//                part.Transform.localPosition =
//                    part.FinalLocalPosition + Vector3.up * startHeight;
//            }

//            float elapsed = 0f;

//            while (elapsed < moveDuration)
//            {
//                elapsed += Time.deltaTime;

//                float progress = Mathf.Clamp01(elapsed / moveDuration);
//                float easedProgress = Mathf.SmoothStep(0f, 1f, progress);

//                foreach (BuildPart part in group)
//                {
//                    Vector3 startPosition =
//                        part.FinalLocalPosition + Vector3.up * startHeight;

//                    part.Transform.localPosition = Vector3.Lerp(
//                        startPosition,
//                        part.FinalLocalPosition,
//                        easedProgress
//                    );
//                }

//                yield return null;
//            }

//            foreach (BuildPart part in group)
//            {
//                part.Transform.localPosition = part.FinalLocalPosition;
//            }

//            yield return new WaitForSeconds(groupInterval);
//        }

//        constructionRoutine = null;
//    }

//    private void ResetParts()
//    {
//        foreach (BuildPart part in parts)
//        {
//            part.Transform.localPosition = part.FinalLocalPosition;
//            part.Transform.gameObject.SetActive(false);
//        }
//    }

//    private void StopCurrentRoutine()
//    {
//        if (constructionRoutine == null)
//        {
//            return;
//        }

//        StopCoroutine(constructionRoutine);
//        constructionRoutine = null;
//    }

//    private void OnDisable()
//    {
//        ShowCompleted();
//    }
//}




using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ConstructionController : MonoBehaviour
{
    [Header("연출 설정")]
    [SerializeField] private float startHeight = 2f;
    [SerializeField] private float moveDuration = 0.6f;
    [SerializeField] private float interval = 0.12f;
    [SerializeField] private bool playOnStart = true;

    private readonly List<BuildPart> parts = new();
    private Coroutine constructionRoutine;

    private sealed class BuildPart
    {
        public Transform Transform;
        public Vector3 FinalLocalPosition;
        public float BottomHeight;
    }

    private void Awake()
    {
        CollectParts();
    }

    //private void Start()
    //{
    //    if (playOnStart)
    //    {
    //        PlayConstruction();
    //    }
    //}

    private IEnumerator Start()
    {
        if (!playOnStart)
            yield break;

        ResetParts(); // 시작 즉시 광화문 숨김

        yield return new WaitForSeconds(5f);

        PlayConstruction();
    }

    [ContextMenu("Play Construction")]
    public void PlayConstruction()
    {
        if (constructionRoutine != null)
        {
            StopCoroutine(constructionRoutine);
        }

        constructionRoutine = StartCoroutine(ConstructionSequence());
    }

    [ContextMenu("Show Completed")]
    public void ShowCompleted()
    {
        StopCurrentRoutine();

        foreach (BuildPart part in parts)
        {
            part.Transform.gameObject.SetActive(true);
            part.Transform.localPosition = part.FinalLocalPosition;
        }
    }

    private void CollectParts()
    {
        parts.Clear();

        foreach (Transform child in transform)
        {
            Renderer childRenderer = child.GetComponentInChildren<Renderer>();

            if (childRenderer == null)
            {
                continue;
            }

            parts.Add(new BuildPart
            {
                Transform = child,
                FinalLocalPosition = child.localPosition,
                BottomHeight = childRenderer.bounds.min.y
            });
        }

        // 아래쪽 부품부터 위쪽 부품 순서로 정렬
        parts.Sort((a, b) => a.BottomHeight.CompareTo(b.BottomHeight));
    }

    private IEnumerator ConstructionSequence()
    {
        //ResetParts();

        foreach (BuildPart part in parts)
        {
            part.Transform.gameObject.SetActive(true);

            Vector3 startPosition =
                part.FinalLocalPosition + Vector3.up * startHeight;

            part.Transform.localPosition = startPosition;

            float elapsed = 0f;

            while (elapsed < moveDuration)
            {
                elapsed += Time.deltaTime;

                float progress = Mathf.Clamp01(elapsed / moveDuration);
                float easedProgress = Mathf.SmoothStep(0f, 1f, progress);

                part.Transform.localPosition = Vector3.Lerp(
                    startPosition,
                    part.FinalLocalPosition,
                    easedProgress
                );

                yield return null;
            }

            part.Transform.localPosition = part.FinalLocalPosition;

            yield return new WaitForSeconds(interval);
        }

        constructionRoutine = null;
    }

    private void ResetParts()
    {
        foreach (BuildPart part in parts)
        {
            part.Transform.localPosition = part.FinalLocalPosition;
            part.Transform.gameObject.SetActive(false);
        }
    }

    private void StopCurrentRoutine()
    {
        if (constructionRoutine == null)
        {
            return;
        }

        StopCoroutine(constructionRoutine);
        constructionRoutine = null;
    }

    private void OnDisable()
    {
        ShowCompleted();
    }
}