using System.Collections;
using UnityEngine;

// 짧은 효과음(SFX) 재생 전담 매니저.
// 재료 클릭, 팻말/개수대 클릭, 음료 제작, 주문 성공/실패 등 여러 스크립트에서
// 공통으로 재생해야 하는 효과음을 한 곳에서 관리한다.
public class SfxManager : MonoBehaviour
{
    public static SfxManager instance;

    [Header("손님")]
    [SerializeField] AudioClip customerEnterSfx;  // 손님 입장
    [SerializeField, Range(0f, 2f)] float customerEnterVolume = 0.5f;

    [Header("팻말 / 개수대")]
    [SerializeField] AudioClip signClickSfx;      // 팻말 클릭
    [SerializeField, Range(0f, 2f)] float signClickVolume = 0.3f;
    [SerializeField] AudioClip sinkWaterSfx;      // 개수대 클릭 - 물 흐르는 소리
    [SerializeField] float sinkWaterDuration = 1f; // 원본이 길어서(루프용) 앞부분만 재생
    [SerializeField, Range(0f, 2f)] float sinkWaterVolume = 0.6f;

    [Header("음료 제작 / 주문 결과")]
    [SerializeField] AudioClip drinkCraftSfx;     // 음료 제작 '뿅'
    [SerializeField, Range(0f, 2f)] float drinkCraftVolume = 0.42f;
    [SerializeField] AudioClip orderSuccessSfx;   // 주문 성공 '뾰로롱'
    [SerializeField, Range(0f, 2f)] float orderSuccessVolume = 0.3f;
    [SerializeField] AudioClip orderFailSfx;      // 주문 실패 '삐-'
    [SerializeField, Range(0f, 2f)] float orderFailVolume = 0.3f;
    [SerializeField] AudioClip timeRunningOutSfx; // 시간 임박(호감도 경고)
    [SerializeField, Range(0f, 2f)] float timeRunningOutVolume = 0.3f;

    [Header("재료별 효과음")]
    [SerializeField] AudioClip shotSfx;           // 샷
    [SerializeField] float shotDuration = 0.5f;   // 0.5초 안에 끝나도록 자름
    [SerializeField, Range(0f, 2f)] float shotVolume = 0.09f;
    [SerializeField] AudioClip liquidSfx;         // 물/우유/탄산수 등 액체류
    [SerializeField, Range(0f, 2f)] float liquidVolume = 0.42f;
    [SerializeField] AudioClip iceSfx;            // 얼음
    [SerializeField, Range(0f, 2f)] float iceVolume = 0.6f;
    [SerializeField] AudioClip fruitSfx;          // 딸기/오렌지 '툭'
    [SerializeField, Range(0f, 2f)] float fruitVolume = 0.9f;
    [SerializeField] AudioClip powderSfx;         // 말차/아이스티 가루
    [SerializeField, Range(0f, 2f)] float powderVolume = 0.6f;
    [SerializeField] AudioClip syrupSfx;          // 시럽류
    [SerializeField, Range(0f, 2f)] float syrupVolume = 0.6f;
    [SerializeField] AudioClip ingredientRemoveSfx; // In1~In4 슬롯 클릭해서 재료 빼기
    [SerializeField, Range(0f, 2f)] float ingredientRemoveVolume = 0.6f;

    private AudioSource oneShotSource; // 겹쳐 재생되는 짧은 효과음용
    private AudioSource sinkSource;    // 길이를 잘라서 재생해야 하는 물소리 전용
    private Coroutine sinkStopRoutine;
    private AudioSource shotSource;    // 길이를 잘라서 재생해야 하는 샷 소리 전용
    private Coroutine shotStopRoutine;

    // 설정창의 효과음 볼륨 슬라이더(0~1)가 곱해지는 값.
    // SettingsManager.Awake()의 SetMasterVolume() 호출을 기다리지 않고 스스로 저장된 값을
    // 읽어온다 - Unity는 스크립트 간 Awake() 순서를 보장하지 않아서, 이 Awake()가 먼저
    // 실행되면 저장된 음량이 반영되기 전에 기본값(1)으로 재생이 시작될 수 있기 때문이다.
    private float masterVolume = 1f;

    void Awake()
    {
        instance = this;

        masterVolume = SettingsManager.LoadSfxVolume();

        oneShotSource = gameObject.AddComponent<AudioSource>();
        oneShotSource.playOnAwake = false;

        sinkSource = gameObject.AddComponent<AudioSource>();
        sinkSource.playOnAwake = false;

        shotSource = gameObject.AddComponent<AudioSource>();
        shotSource.playOnAwake = false;
    }

    // SettingsManager의 효과음 볼륨 슬라이더에서 호출
    public void SetMasterVolume(float value) => masterVolume = Mathf.Clamp01(value);

    public void PlayCustomerEnter() => Play(customerEnterSfx, customerEnterVolume);
    public void PlaySignClick() => Play(signClickSfx, signClickVolume);
    public void PlayDrinkCraft() => Play(drinkCraftSfx, drinkCraftVolume);
    public void PlayOrderSuccess() => Play(orderSuccessSfx, orderSuccessVolume);
    public void PlayOrderFail() => Play(orderFailSfx, orderFailVolume);
    public void PlayTimeRunningOut() => Play(timeRunningOutSfx, timeRunningOutVolume);
    public void PlayIngredientRemove() => Play(ingredientRemoveSfx, ingredientRemoveVolume);

    public void PlaySinkWater()
    {
        PlayTrimmed(sinkSource, sinkWaterSfx, sinkWaterDuration, sinkWaterVolume, ref sinkStopRoutine);
    }

    public void PlayShot()
    {
        PlayTrimmed(shotSource, shotSfx, shotDuration, shotVolume, ref shotStopRoutine);
    }

    // 재료 종류에 맞는 효과음을 재생한다 (Ingredient.OnMouseDown에서 호출)
    public void PlayIngredientSfx(IngredientType type)
    {
        switch (type)
        {
            case IngredientType.Shot:
                PlayShot();
                break;

            case IngredientType.Water:
            case IngredientType.Milk:
            case IngredientType.Sparkling:
                Play(liquidSfx, liquidVolume);
                break;

            case IngredientType.Ice:
                Play(iceSfx, iceVolume);
                break;

            case IngredientType.Strawberry:
            case IngredientType.Orange:
                Play(fruitSfx, fruitVolume);
                break;

            case IngredientType.IceTeaPeach:
            case IngredientType.IceTeaLemon:
            case IngredientType.MatchaPowder:
                Play(powderSfx, powderVolume);
                break;

            case IngredientType.SugarSyrup:
            case IngredientType.HazelnutSyrup:
            case IngredientType.CaramelSyrup:
            case IngredientType.VanillaSyrup:
                Play(syrupSfx, syrupVolume);
                break;
        }
    }

    void Play(AudioClip clip, float volume = 1f)
    {
        if (clip == null || oneShotSource == null) return;
        oneShotSource.PlayOneShot(clip, volume * masterVolume);
    }

    // 원본 클립이 길어도(루프용 등) 지정한 길이만큼만 재생하고 끊는다.
    void PlayTrimmed(AudioSource source, AudioClip clip, float duration, float volume, ref Coroutine stopRoutine)
    {
        if (clip == null || source == null) return;

        source.Stop();
        source.clip = clip;
        source.volume = volume * masterVolume;
        source.Play();

        if (stopRoutine != null) StopCoroutine(stopRoutine);
        stopRoutine = StartCoroutine(StopAfter(source, duration));
    }

    IEnumerator StopAfter(AudioSource source, float duration)
    {
        yield return new WaitForSeconds(duration);
        if (source != null) source.Stop();
    }
}
