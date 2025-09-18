package com.ssafy.jeolyakmon.ai.service;

import com.ssafy.jeolyakmon.ai.dto.CategorySpendDTO;
import com.ssafy.jeolyakmon.ai.dto.PetInfoDTO;
import com.ssafy.jeolyakmon.ai.dto.PetStatsDTO;
import com.ssafy.jeolyakmon.ai.dto.UserStateResponse;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.Budget;
import com.ssafy.jeolyakmon.entity.Pet;
import com.ssafy.jeolyakmon.entity.PetStat;
import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.pet.repository.PetRepository;
import com.ssafy.jeolyakmon.pet.repository.PetStatsRepository;
import java.time.LocalDate;
import java.util.List;
import java.util.Optional;
import lombok.RequiredArgsConstructor;
import org.springframework.security.core.userdetails.UserDetails;
import org.springframework.stereotype.Service;

@Service
@RequiredArgsConstructor
public class UserStateServiceImpl implements UserStateService {

    private final PetRepository petRepository;
    private final PetStatsRepository petStatsRepository;
    private final UserRepository userRepository;

    @Override
    public UserStateResponse getState(UserDetails userDetails) {
        String publicId = userDetails.getUsername();

        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new IllegalArgumentException("사용자를 찾을 수 없습니다."));

        LocalDate thisMonth = LocalDate.now().withDayOfMonth(1);

        Budget budget = new Budget();
        List<Pet> petList = petRepository.findByUserPublicId(user.getPublicId());

        if (petList.isEmpty()) {
            // 사용자가 소유한 펫이 없는 경우 에러 처리
        }
        // 첫 번째 펫을 가져옴 (MVP에서는 하나의 펫만 고려)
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

        // TODO: 어제 카테고리별 지출 내역 조회로직 추가
        CategorySpendDTO dailySpend = null;

        // TODO: yDailySpend, yCash, monthToDateSpend 계산 로직 추가
        UserStateResponse response = UserStateResponse.builder()
                .username(user.getName())
                .stage(pet.getStage())
                .today(LocalDate.now())
                .monthlyBudget(null)
                .monthToDateSpend(null) // 1 ~ N 일 까지의 누적 지출
                .yDailyBudget(null) // 일일 예산 (월 예산 / 30)
                .yDailySpend(null) // 어제 지출
                .yCash(null) // yDailyBudget - yDailySpend 0 보다 작으면 0
                .totalSavings(user.getTotalSaving())
                .petInfo(petinfo)
                .dailySpend(null) // 어제 카테고리별 지출
                .build();


        return null;
    }

    @Override
    public UserStateResponse getStatetest(String publicId) {
        return UserStateResponse.builder()
                .username("gildong")
                .today(LocalDate.parse("2025-09-15"))
                .monthlyBudget(1000000L)
                .monthToDateSpend(700000L)
                .yDailyBudget(20000L)
                .yDailySpend(23000L)
                .yCash(0L)
                .totalSavings(350000L)
                .petInfo(PetInfoDTO.builder()
                        .name("dog")
                        .species("dog")
                        .stage(2)
                        .stats(PetStatsDTO.builder()
                                .hp(50)
                                .atk(40)
                                .def(20)
                                .spd(30)
                                .crit(10)
                                .build())
                        .build())
                .dailySpend(List.of(
                        CategorySpendDTO.builder().category("식비").amount(15000).build(),
                        CategorySpendDTO.builder().category("카페 간식").amount(6000).build(),
                        CategorySpendDTO.builder().category("교통").amount(2000).build()
                ))
                .periodStart(LocalDate.parse("2025-09-01"))
                .asOfDate(LocalDate.parse("2025-09-15"))
                .build();
    }
}
