using System;
using UnityEngine;

public sealed class MainScenePuzzleHost : MonoBehaviour
{
    [Serializable]
    private sealed class Binding
    {
        [SerializeField] private string placeId;
        [SerializeField] private GameObject puzzleRoot;
        [SerializeField] private GameObject[] activateOnStart;
        [SerializeField] private Canvas[] overlayCanvases;
        public GameObject PuzzleRoot => puzzleRoot;
        public bool Matches(string id) => placeId == id;
        public void SetVisible(bool visible)
        {
            if (puzzleRoot != null) puzzleRoot.SetActive(visible);
            if (!visible) return;
            foreach (GameObject target in activateOnStart) if (target != null) target.SetActive(true);
            foreach (Canvas canvas in overlayCanvases)
            {
                if (canvas == null) continue;
                canvas.gameObject.SetActive(true);
                canvas.overrideSorting = true;
            }
        }
    }

    [SerializeField] private Camera arCamera;
    [SerializeField] private Transform puzzleStagingRoot;
    [SerializeField] private Binding[] bindings;

    public bool StartSelectedPlace(string placeId)
    {
        Binding selected = null;
        foreach (Binding binding in bindings)
        {
            bool visible = binding != null && binding.Matches(placeId);
            binding?.SetVisible(visible);
            if (visible) selected = binding;
        }
        if (selected == null || arCamera == null || puzzleStagingRoot == null) return false;

        Transform root = selected.PuzzleRoot.transform;
        Vector3 forward = Vector3.ProjectOnPlane(arCamera.transform.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < .001f) forward = Vector3.forward;
        root.position = arCamera.transform.position + forward * 2f + Vector3.down * .25f;
        root.rotation = Quaternion.LookRotation(-forward, Vector3.up);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log(
            $"[MainScenePuzzleHost] placeId={placeId}, wrapper={selected.PuzzleRoot.name}, " +
            $"activeSelf={selected.PuzzleRoot.activeSelf}, " +
            $"activeInHierarchy={selected.PuzzleRoot.activeInHierarchy}, " +
            $"worldPosition={root.position}, localScale={root.localScale}",
            this);
#endif
        return true;
    }
}
