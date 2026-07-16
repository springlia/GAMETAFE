// 비하인드 갤러리 잠금 해제에 필요한 누적 만족도 기준치.
// 아직 실제 기준치가 정해지지 않아 임시값(1000)을 쓰고 있다. 값이 정해지면 여기 하나만
// 바꾸면 BehindButton(로비)과 SatisfactionManager(정산창 안내 문구) 양쪽에 모두 반영된다.
public static class BehindUnlockConfig
{
    public const int Threshold = 1000; // TODO: 임시값 - 실제 기준 누적 만족도로 교체 필요
}
