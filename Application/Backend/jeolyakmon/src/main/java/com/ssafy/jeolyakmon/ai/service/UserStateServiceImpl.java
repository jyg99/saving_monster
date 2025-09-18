package com.ssafy.jeolyakmon.ai.service;

import com.ssafy.jeolyakmon.ai.dto.CategorySpendDTO;
import com.ssafy.jeolyakmon.ai.dto.PetInfoDTO;
import com.ssafy.jeolyakmon.ai.dto.PetStatsDTO;
import com.ssafy.jeolyakmon.ai.dto.UserStateResponse;
import com.ssafy.jeolyakmon.card.dto.Response.DaySpendDto;
import com.ssafy.jeolyakmon.card.repository.BudgetRepository;
import com.ssafy.jeolyakmon.card.service.CardService;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.Budget;
import com.ssafy.jeolyakmon.entity.Pet;
import com.ssafy.jeolyakmon.entity.PetStat;
import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.pet.repository.PetRepository;
import com.ssafy.jeolyakmon.pet.repository.PetStatsRepository;
import java.time.LocalDate;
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
            "식비", "카페", "술, 유흥", "쇼핑", "취미, 여가", "미용", "여행, 숙박"
    );

    @Override
    public UserStateResponse getState(UserDetails userDetails) {
        String publicId = userDetails.getUsername();

        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new IllegalArgumentException("사용자를 찾을 수 없습니다."));

        LocalDate thisMonth = LocalDate.now().withDayOfMonth(1);

        Budget budget = budgetRepository.findByUserIdAndMonth(user.getId(), thisMonth);
        // budget이 null일 경우에 대한 처리 (예: 기본값 설정)
        if (budget == null) {
            // TODO: 예외를 던지거나 기본 예산을 설정하는 로직 추가
        }

        List<Pet> petList = petRepository.findByUserPublicId(user.getPublicId());

        if (petList.isEmpty()) {
            // 사용자가 소유한 펫이 없는 경우 에러 처리 (필요시 예외)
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

        // 카테고리별 합계(Long) 준비 (표시 순서를 위해 LinkedHashMap)
        Map<String, Long> sums = new LinkedHashMap<>();
        for (String name : CATEGORY_NAMES) sums.put(name, 0L);

        if (spends != null) {
            for (DaySpendDto dto : spends) {
                if (dto == null || dto.getCatType() == null || dto.getAmount() == null) continue;
                String cat = dto.getCatType();
                if (!sums.containsKey(cat)) continue; // 정의된 카테고리만 집계
                sums.put(cat, sums.get(cat) + dto.getAmount());
            }
        }

        // Long → Integer 변환(오버플로 방지 클램프) 후 DTO 리스트로 변환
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

        // TODO: yDailySpend, yCash, monthToDateSpend 계산 로직 추가
        UserStateResponse response = UserStateResponse.builder()
                .username(user.getName())
                .stage(pet.getStage())
                .today(LocalDate.now())
                .monthlyBudget(budget.getMonthlyBudget().longValue())
                .monthToDateSpend(null) // 1 ~ N 일 까지의 누적 지출
                .yDailyBudget(budget.getYDailyBudget().longValue())     // 일일 예산 (월 예산 / 30)
                .yDailySpend(null)      // 어제 지출 총합 (원하면 sums.values() 합산해서 넣으면 됨)
                .yCash(null)            // yDailyBudget - yDailySpend 0 보다 작으면 0
                .totalSavings(user.getTotalSaving())
                .petInfo(petinfo)
                .dailySpend(dailySpend)
                .build();

        return response; // ✅ null 반환 대신 응답 반환
    }
}
