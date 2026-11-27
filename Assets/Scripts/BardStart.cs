using UnityEngine;

public class BardStart : MonoBehaviour
{
    public AudioSource bgmSource;
    public float startTime = 0.9f; // 시작하고 싶은 시간 (초 단위)

    void Start()
    {
        // 1. Play On Awake가 켜져 있다면 끄거나, Stop 후 시간 설정
        bgmSource.time = startTime;
        bgmSource.Play();
    }
}
