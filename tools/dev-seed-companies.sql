-- Dane deweloperskie (TSK-055): dwie spółki DEMONSTRACYJNE do lokalnej pracy z kontekstem spółki.
-- To nie są rzeczywiste spółki; kody DEV1/DEV2 są jawnie fikcyjne (nie ma literału ESL).
-- Uruchamiaj tylko jawnie: tools/dev-db.(ps1|sh) seed. Skrypt jest idempotentny i nie tworzy kont ani członkostw.
INSERT INTO erp."Company" ("DataAreaId", "CompanyName", "IsActive")
VALUES ('DEV1', 'Spółka demonstracyjna 1', TRUE),
       ('DEV2', 'Spółka demonstracyjna 2', TRUE)
ON CONFLICT ("DataAreaId") DO NOTHING;

-- TSK-017: etapy szans do lokalnej pracy z procesem sprzedaży. To DEMONSTRACYJNA wartość robocza z propozycji procesu
-- (04-procesy-docelowe-AX2012.md, 5.2), nie zatwierdzony słownik produkcyjny. Idempotentne po nazwie etapu.
INSERT INTO erp."CrmOpportunityStageTable" ("Name", "Sequence", "IsDefault", "IsActive")
SELECT v.name, v.seq, v.is_default, TRUE
FROM (VALUES ('Kwalifikacja', 1, TRUE), ('Analiza potrzeb', 2, FALSE), ('Ofertowanie', 3, FALSE), ('Negocjacje', 4, FALSE)) AS v(name, seq, is_default)
WHERE NOT EXISTS (SELECT 1 FROM erp."CrmOpportunityStageTable" s WHERE s."Name" = v.name);
