@AGENTS.md

# Claude Code — implementacja Gr8B

Wspólne reguły techniczne i biznesowe znajdują się w importowanym AGENTS.md. Ten plik opisuje wyłącznie sposób realizacji prac przez Claude Code.

1. Rozpoczynaj od konkretnego US/TSK na GitHub. Przeczytaj kryteria rodzica, zależności i specyfikację, następnie zapisz krótki zakres planowanej zmiany.
2. Sprawdź bieżący kod i zastane zmiany. Wykonuj pracę na gałęzi implementacyjnej od właściwej bazy, zachowując cudze zmiany; nie traktuj gałęzi dokumentacji jako docelowej gałęzi implementacji.
   Stosuj [politykę Git](Gr8B/docs/process/branch-policy.md), osobny worktree i nazwę task/tsk-NNN-description lub story/us-NNN-description. Pierwszą gałąź utwórz od origin/master po scaleniu PR dokumentacji; nie współdziel katalogu roboczego z Codexem.
3. Implementuj wskazany task lub małe story. Jeżeli odkryjesz potrzebę zmiany decyzji biznesowej, opisz ją do uzgodnienia z właścicielem procesu/Codexem; kontynuuj część od niej niezależną.
4. Wykonaj sprawdzenia adekwatne do ryzyka, bez używania bazy produkcyjnej ani bazy użytkownika jako środowiska testowego.
5. Przygotuj PR z US/TSK, opisem zachowania, dowodami walidacji i ograniczeniami. Nie oznaczaj całego story jako ukończonego po wykonaniu tylko jednego taska.
6. Uwagi code review i peer review poprawiaj w tym samym zakresie, podając dowód sprawdzenia. Rozbieżności funkcjonalnych nie rozwiązuj arbitralną zmianą kryteriów odbioru.

Pierwsze zlecenie: [instrukcja US-001 / TSK-001](Gr8B/docs/backlog/CLAUDE-FIRST-TASK.md). Aktualność i kolejność prac zawsze sprawdź na GitHub.

Po rozpoczęciu nowej sesji sprawdź w `/memory`, czy instrukcje projektu i import AGENTS.md zostały wczytane. Preferuj uruchamianie narzędzia z katalogu głównego repozytorium, obok Gr8B.sln.
