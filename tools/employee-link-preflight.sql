-- US-002: wskaźnik gotowości do jawnego przypisania pracownika.
-- Uruchamiaj na izolowanej kopii. Wynik zawiera tylko sumy dla spółki.
-- Kandydat po e-mailu jest wskazówką do sprawdzenia, bez skutku dla uprawnień.
WITH active_employee_counts AS (
    SELECT lower("Email") AS email_key, count(*) AS candidate_count
    FROM erp."Employees"
    WHERE "IsActive" AND "Email" IS NOT NULL
    GROUP BY lower("Email")
),
membership_candidates AS (
    SELECT c."DataAreaId" AS company,
           u."Id" IS NULL AS missing_account,
           coalesce(e.candidate_count, 0) AS candidate_count
    FROM erp."CompanyMembership" AS m
    JOIN erp."Company" AS c ON c."RecId" = m."CompanyRecId" AND c."IsActive"
    LEFT JOIN auth."AspNetUsers" AS u ON u."Id" = m."UserId"
    LEFT JOIN active_employee_counts AS e ON e.email_key = nullif(lower(btrim(u."Email")), '')
    WHERE m."RevokedDateTime" IS NULL
),
totals AS (
    SELECT company, count(*) AS active_memberships,
           count(*) FILTER (WHERE missing_account) AS missing_account,
           count(*) FILTER (WHERE NOT missing_account AND candidate_count = 0) AS no_employee_candidate,
           count(*) FILTER (WHERE NOT missing_account AND candidate_count = 1) AS one_employee_candidate,
           count(*) FILTER (WHERE NOT missing_account AND candidate_count > 1) AS ambiguous_employee_candidates
    FROM membership_candidates
    GROUP BY company
)
SELECT c."DataAreaId" AS company,
       coalesce(t.active_memberships, 0) AS active_memberships,
       coalesce(t.missing_account, 0) AS missing_account,
       coalesce(t.no_employee_candidate, 0) AS no_employee_candidate,
       coalesce(t.one_employee_candidate, 0) AS one_employee_candidate,
       coalesce(t.ambiguous_employee_candidates, 0) AS ambiguous_employee_candidates
FROM erp."Company" AS c
LEFT JOIN totals AS t ON t.company = c."DataAreaId"
WHERE c."IsActive"
ORDER BY company;
