using UnityEngine;

// 관리자용 테스트 명령어.
// D를 누른 상태로 숫자 키를 누르면 해당 날짜로 즉시 이동해서 바로 영업을 연다.
// D+1~D+9 -> 1~9일차, D+0 -> 10일차, D+(-) -> 11일차, D+(=) -> 12일차
// Shift+E -> 지금 재생 중인 스토리 영상을 강제로 스킵 (플레이어는 정상적으로 스킵 불가)
// Shift+W -> 누적 만족도를 1000으로 설정 (비하인드 잠금 해제 테스트용)
public class DebugCommands : MonoBehaviour
{
    void Update()
    {
        if ((Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) && Input.GetKeyDown(KeyCode.E))
        {
            StoryVideoManager.instance?.SkipCurrent();
        }

        if ((Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) && Input.GetKeyDown(KeyCode.W))
        {
            var (day, gauge, _) = SatisfactionManager.LoadProgress();
            SatisfactionManager.SaveProgress(day, gauge, 1000);
            Debug.Log("[Debug] 누적 만족도를 1000으로 설정했습니다.");

            // 지금 로비 화면이라 비하인드 버튼이 떠 있으면 씬을 새로고침하지 않아도 바로 갱신
            foreach (var button in FindObjectsByType<BehindButton>(FindObjectsSortMode.None))
                button.RefreshUnlockState();
        }

        if (!Input.GetKey(KeyCode.D)) return;

        int dayNumber = 0;

        for (int i = 0; i <= 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i))
            {
                dayNumber = i == 0 ? 10 : i;
                break;
            }
        }

        if (dayNumber == 0 && (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)))
            dayNumber = 11;

        if (dayNumber == 0 && Input.GetKeyDown(KeyCode.Equals))
            dayNumber = 12;

        if (dayNumber == 0) return;

        if (DayManager.instance == null)
        {
            Debug.LogWarning("[Debug] DayManager가 씬에 없습니다.");
            return;
        }

        DayManager.instance.JumpToDay(dayNumber - 1);
    }
}
