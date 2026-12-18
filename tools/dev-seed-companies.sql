-- Dane deweloperskie (TSK-055): dwie spółki DEMONSTRACYJNE do lokalnej pracy z kontekstem spółki.
-- To nie są rzeczywiste spółki; kody DEV1/DEV2 są jawnie fikcyjne (nie ma literału ESL).
-- Uruchamiaj tylko jawnie: tools/dev-db.(ps1|sh) seed. Skrypt jest idempotentny i nie tworzy kont ani członkostw.
INSERT INTO erp."Company" ("DataAreaId", "CompanyName", "IsActive")
VALUES ('DEV1', 'Spółka demonstracyjna 1', TRUE),
       ('DEV2', 'Spółka demonstracyjna 2', TRUE)
ON CONFLICT ("DataAreaId") DO NOTHING;

-- TSK-017: etapy szans do lokalnej pracy z procesem sprzedaży. To DEMONSTRACYJNA wartość robocza z propozycji procesu
-- (04-procesy-docelowe-AX2012.md, 5.2), nie zatwierdzony słownik produkcyjny. Słownik jest osobny dla każdej spółki;
-- seed zakłada te same etapy w DEV1 i DEV2, a spółki mogą je potem zmieniać niezależnie. Idempotentne po (spółka, nazwa).
INSERT INTO erp."CrmOpportunityStageTable" ("DataAreaId", "Name", "Sequence", "IsDefault", "IsActive")
SELECT c.code, v.name, v.seq, v.is_default, TRUE
FROM (VALUES ('DEV1'), ('DEV2')) AS c(code)
CROSS JOIN (VALUES ('Kwalifikacja', 1, TRUE), ('Analiza potrzeb', 2, FALSE), ('Ofertowanie', 3, FALSE), ('Negocjacje', 4, FALSE)) AS v(name, seq, is_default)
ON CONFLICT ("DataAreaId", "Name") DO NOTHING;
