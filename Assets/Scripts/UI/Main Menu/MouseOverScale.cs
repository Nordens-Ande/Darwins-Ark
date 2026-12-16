using System.Collections;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(BoxCollider))]
public class MouseOverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private MousePositionManager mouseManager;

    [SerializeField] private float animationTime = 0.5f;

    [Space]

    [SerializeField, ReadOnly] private Vector3 startPosition;
    [SerializeField] private Vector3 endPosition;

    [Space]

    [SerializeField, ReadOnly] private Vector3 startScale;
    [SerializeField] private Vector3 endScale;

    //[Space]

    //[SerializeField] private bool resizeSubSigns = true;
    //[SerializeField] private float subSignScale = 1.1f;

    [Space]

    [SerializeField] private bool isOpen;

    [SerializeField, ReadOnly] private Camera mainCamera;
    private BoxCollider hitbox;

    private Coroutine scaleAnimation;

    private void Start()
    {
        if (mainCamera == null)
            mainCamera = GameObject.FindGameObjectWithTag("MainCamera").GetComponent<Camera>();

        mouseManager = MousePositionManager.Instance;
        hitbox = GetComponent<BoxCollider>();

        startPosition = transform.localPosition;
        startScale = transform.localScale;
    }

    private void OnValidate()
    {
        startPosition = transform.localPosition;
        startScale = transform.localScale;
    }

    // Update is called once per frame
    //private void Update()
    //{
    //    if (mouseManager.CurrentHit.collider == hitbox)
    //    {
    //        transform.localPosition = endPos;
    //        transform.localScale = endScale;
    //    }
    //    else
    //    {
    //        transform.localPosition = startPos;
    //        transform.localScale = startScale;
    //    }
    //}

    public void OnPointerEnter(PointerEventData eventData)
    {
        isOpen = true;

        if (scaleAnimation != null)
            StopCoroutine(scaleAnimation);

        scaleAnimation = StartCoroutine(Animate());
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isOpen = false;

        if (scaleAnimation != null)
            StopCoroutine(scaleAnimation);

        scaleAnimation = StartCoroutine(Animate());
    }

    private void FixedUpdate()
    {

    }

    private IEnumerator Animate()
    {
        float elapsed = 0f;

        Vector3 initialPos = transform.localPosition;
        Vector3 targetPos = isOpen ? endPosition : startPosition;

        Vector3 initialScale = transform.localScale;
        Vector3 targetScale = isOpen ? endScale : startScale;

        while (elapsed < animationTime)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / animationTime);
            float smoothT = 1f - Mathf.Pow(1f - t, 3f);

            Vector3 newPos = Vector3.Lerp(initialPos, targetPos, smoothT);
            Vector3 newScale = Vector3.Lerp(initialScale, targetScale, smoothT);

            transform.localPosition = newPos;
            transform.localScale = newScale;

            yield return null;
        }

        transform.localPosition = targetPos;
        transform.localScale = targetScale;

        scaleAnimation = null;
    }
}
