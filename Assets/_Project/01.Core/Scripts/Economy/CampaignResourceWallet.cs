using System;
using System.Runtime.CompilerServices;

namespace Project.Core.Economy
{
    /// <summary>
    /// 캠페인 4대 자원의 보유량, 증감 검증, 변경 이벤트를 관리하는 순수 C# 도메인 모델입니다.
    /// </summary>
    public sealed class CampaignResourceWallet
    {
        #region Constants
        /// <summary>관리 대상 자원 종류의 총 개수.</summary>
        public const int ResourceTypeCount = 4;
        #endregion

        #region Fields
        // ResourceType 열거형 값(0~3)을 인덱스로 직접 매핑 (Dictionary 룩업 및 GC 완전 배제)
        private readonly int[] _amounts = new int[ResourceTypeCount];
        #endregion

        #region Events
        /// <summary>
        /// 자원 보유량이 변경되었을 때 (자원 종류, 변경 후 보유량, 증감량 delta)를 발행합니다.
        /// </summary>
        public event Action<ResourceType, int, int> OnResourceChanged;
        #endregion

        #region Constructors
        /// <summary>
        /// 초기 자원 수량을 지정하여 자원 보관소를 생성합니다.
        /// </summary>
        public CampaignResourceWallet(
            int initialGold = 0,
            int initialFood = 0,
            int initialArcaneEssence = 0,
            int initialLeylineWedge = 0)
        {
            _amounts[(int)ResourceType.Gold] = Math.Max(0, initialGold);
            _amounts[(int)ResourceType.Food] = Math.Max(0, initialFood);
            _amounts[(int)ResourceType.ArcaneEssence] = Math.Max(0, initialArcaneEssence);
            _amounts[(int)ResourceType.LeylineWedge] = Math.Max(0, initialLeylineWedge);
        }
        #endregion

        #region Public Methods
        /// <summary>지정 자원의 현재 보유량을 반환합니다.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetAmount(ResourceType type)
        {
            return _amounts[ValidateIndex(type)];
        }

        /// <summary>지정 자원을 요구 수량 이상 보유하고 있는지 검사합니다.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool HasEnough(ResourceType type, int requiredAmount)
        {
            if (requiredAmount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(requiredAmount));
            }

            return _amounts[ValidateIndex(type)] >= requiredAmount;
        }

        /// <summary>
        /// 지정 자원의 보유량을 특정 값으로 직접 설정합니다. (세이브 데이터 로드 및 디버그용)
        /// </summary>
        public void SetAmount(ResourceType type, int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            int index = ValidateIndex(type);
            int current = _amounts[index];
            int delta = amount - current;

            if (delta == 0) return;

            _amounts[index] = amount;
            OnResourceChanged?.Invoke(type, amount, delta);
        }

        /// <summary>지정 자원을 증가시키고 변경 이벤트를 발행합니다.</summary>
        public void Add(ResourceType type, int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (amount == 0) return;

            int index = ValidateIndex(type);
            int current = _amounts[index];
            int next = amount > int.MaxValue - current ? int.MaxValue : current + amount;
            int actualDelta = next - current;

            if (actualDelta == 0) return;

            _amounts[index] = next;
            OnResourceChanged?.Invoke(type, next, actualDelta);
        }

        /// <summary>
        /// 보유량이 충분할 때만 자원을 전액 차감합니다. 부족하면 상태를 변경하지 않고 false를 반환합니다.
        /// </summary>
        public bool TrySpend(ResourceType type, int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            if (amount == 0) return true;

            int index = ValidateIndex(type);
            int current = _amounts[index];
            if (current < amount) return false;

            int next = current - amount;
            _amounts[index] = next;
            OnResourceChanged?.Invoke(type, next, -amount);
            return true;
        }

        /// <summary>
        /// 요청량만큼 차감하되 보유량이 부족하면 남은 전량만 차감하고, 실제 차감된 수량을 반환합니다.
        /// (결산 3단계 식량 유지비 차감 및 부족분 계산용)
        /// </summary>
        public int ConsumeUpTo(ResourceType type, int requestedAmount)
        {
            if (requestedAmount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(requestedAmount));
            }

            if (requestedAmount == 0) return 0;

            int index = ValidateIndex(type);
            int current = _amounts[index];
            int consumed = Math.Min(current, requestedAmount);

            if (consumed == 0) return 0;

            int next = current - consumed;
            _amounts[index] = next;
            OnResourceChanged?.Invoke(type, next, -consumed);
            return consumed;
        }
        #endregion

        #region Private Methods
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int ValidateIndex(ResourceType type)
        {
            int index = (int)type;
            if ((uint)index >= ResourceTypeCount)
            {
                throw new ArgumentOutOfRangeException(nameof(type), type, "유효하지 않은 자원 타입입니다.");
            }

            return index;
        }
        #endregion
    }
}