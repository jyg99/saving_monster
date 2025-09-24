package com.ssafy.jeolyakmon.ai.service;

import com.ssafy.jeolyakmon.ai.dto.CategorySpendDTO;
import com.ssafy.jeolyakmon.ai.dto.PetInfoDTO;
import com.ssafy.jeolyakmon.ai.dto.PetStatsDTO;
import com.ssafy.jeolyakmon.ai.dto.UserStateResponse;
import com.ssafy.jeolyakmon.card.dto.Response.DaySpendDto;
import com.ssafy.jeolyakmon.card.repository.BudgetRepository;
import com.ssafy.jeolyakmon.card.repository.TransactionsRawRepository;
import com.ssafy.jeolyakmon.card.service.CardService;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.Budget;
import com.ssafy.jeolyakmon.entity.Pet;
import com.ssafy.jeolyakmon.entity.PetStat;
import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.pet.repository.PetRepository;
import com.ssafy.jeolyakmon.pet.repository.PetStatsRepository;
import java.time.DayOfWeek;
import java.time.LocalDate;
import java.time.temporal.TemporalAdjusters;
import java.util.*;
import java.util.stream.Collectors;
import lombok.RequiredArgsConstructor;
import org.springframework.security.core.userdetails.UserDetails;
import org.springframework.stereotype.Service;

@Service
@RequiredArgsConstructor
public class UserStateServiceImpl implements UserStateService {

    private final PetRepository petRepository;
    private final PetStatsRepository petStatsRepository;
    private final UserRepository userRepository;
    private final BudgetRepository budgetRepository;
    private final CardService cardService;

    private static final List<String> CATEGORY_NAMES = List.of(
            "주유", "대형마트", "교통", "교육, 육아", "통신", "해외직구",
            "식비", "카페, 간식", "술, 유흥", "쇼핑", "취미, 여가", "미용", "여행, 숙박"
    );
    private final TransactionsRawRepository transactionsRawRepository;

    @Override
    public UserStateResponse getState(String publicId) {
        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new IllegalArgumentException("사용자를 찾을 수 없습니다."));

        LocalDate today = LocalDate.now();
        LocalDate monthStart = today.withDayOfMonth(1);

        LocalDate firstMonday = monthStart.with(TemporalAdjusters.nextOrSame(DayOfWeek.MONDAY));

        Budget budget = budgetRepository.findByUserIdAndMonth(user.getId(), firstMonday);
        if (budget == null) {
            throw new IllegalArgumentException("예산 정보를 찾을 수 없습니다.");
        }

        List<Pet> petList = petRepository.findByUserPublicId(user.getPublicId());

        if (petList.isEmpty()) {
            throw new IllegalArgumentException("펫 정보를 찾을 수 없습니다.");
        }
        Pet pet = petList.get(0);

        Optional<PetStat> stat = petStatsRepository.findByPets_Id(pet.getId());

        PetStatsDTO petStat = stat
                .map(ps -> PetStatsDTO.builder()
                        .hp(ps.getHp())
                        .atk(ps.getAtk())
                        .def(ps.getDef())
                        .spd(ps.getSpd())
                        .crit(ps.getCrit())
                        .build())
                .orElse(null);

        PetInfoDTO petinfo = PetInfoDTO.builder()
                .name(pet.getName())
                .stats(petStat)
                .stage(pet.getStage())
                .species(pet.getSpecies())
                .build();


        List<DaySpendDto> spends = cardService.findDaySpend(publicId);

        // 카테고리별 합계
        Map<String, Long> sums = new LinkedHashMap<>();
        for (String name : CATEGORY_NAMES) sums.put(name, 0L);

        if (spends != null) {
            for (DaySpendDto dto : spends) {
                if (dto == null || dto.getCatType() == null || dto.getAmount() == null) continue;
                String cat = dto.getCatType();
                if (!sums.containsKey(cat)) continue; 
                sums.put(cat, sums.get(cat) + dto.getAmount());
            }
        }

        // Long → Integer DTO 리스트로 변환
        List<CategorySpendDTO> dailySpend = CATEGORY_NAMES.stream()
                .map(name -> {
                    long v = sums.getOrDefault(name, 0L);
                    int amount = (v > Integer.MAX_VALUE) ? Integer.MAX_VALUE : (int) v;
                    return CategorySpendDTO.builder()
                            .category(name)
                            .amount(amount)
                            .build();
                })
                .collect(Collectors.toList());

        long yDailySpend = (spends == null) ? 0L
                : spends.stream()
                        .mapToLong(d -> d.getAmount() == null ? 0L : d.getAmount())
                        .sum();
        // 일일예산
        long yDailyBudget = (budget == null || budget.getYDailyBudget() == null)
                ? 0L : budget.getYDailyBudget().longValue();

        // 획득 캐시 (음수면 0)
        long yCash = Math.max(0L, yDailyBudget - yDailySpend);

        Long monthToDateSpend = transactionsRawRepository
                .sumAmountByUserAndDateBetween(user.getId(), firstMonday, today);

        
        UserStateResponse response = UserStateResponse.builder()
                .username(user.getName())
                .stage(pet.getStage())
                .today(LocalDate.now())
                .monthlyBudget(budget.getMonthlyBudget().longValue())
                .monthToDateSpend(monthToDateSpend ) // 1 ~ N 일 까지의 누적 지출
                .yDailyBudget(budget.getYDailyBudget().longValue())     // 일일 예산 (월 예산 / 30)
                .yDailySpend(yDailySpend)      // 어제 지출 총합 (원하면 sums.values() 합산해서 넣으면 됨)
                .yCash(yCash)            // yDailyBudget - yDailySpend 0 보다 작으면 0
                .totalSavings(user.getTotalSaving())
                .petInfo(petinfo)
                .dailySpend(dailySpend)
                .periodStart(firstMonday)
                .asOfDate(today)
                .build();

        return response;
    }
}
