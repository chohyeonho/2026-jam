// temp: order 217b. Compiles only when the DOTween modules UI, Audio, Physics, Physics2D and Sprites are on.
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Uses217b : MonoBehaviour
{
    public Image image;
    public TMP_Text text;
    public AudioSource audioSource;
    public Rigidbody body;
    public Rigidbody2D body2D;
    public SpriteRenderer sprite;

    void Start()
    {
        image.DOFade(0f, 1f);
        text.DOFade(0f, 1f);
        audioSource.DOFade(0f, 1f);
        body.DOMove(Vector3.one, 1f);
        body2D.DOMove(Vector2.one, 1f);
        sprite.DOColor(Color.red, 1f);
    }
}
