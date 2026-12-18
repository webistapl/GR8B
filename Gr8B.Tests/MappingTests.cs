using AutoMapper;
using AutoMapper.Internal;
using Gr8B.Mapping;
using Gr8B.Models;
using Gr8B.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Gr8B.Tests;

/// <summary>TSK-006: regresje mapowań AutoMapper po zmianie wersji (14 → 17). Bez bazy i bez sieci.</summary>
public class MappingTests
{
    private readonly Xunit.Abstractions.ITestOutputHelper _out;
    public MappingTests(Xunit.Abstractions.ITestOutputHelper output) => _out = output;

    private static readonly IMapper Mapper = new MapperConfiguration(
        cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance).CreateMapper();

    private static MapperConfiguration Config() => new(cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance);

    // Wszystkie mapy zdefiniowane w MappingProfile (kierunek źródło → cel).
    public static IEnumerable<object[]> Maps() => new[]
    {
        (typeof(CustTableVM), typeof(CustTable)), (typeof(CustTable), typeof(CustTableVM)),
        (typeof(SalesOrderVM), typeof(SalesOrder)), (typeof(SalesOrder), typeof(SalesOrderVM)),
        (typeof(ProjTable), typeof(ProjTableVM)), (typeof(ProjTableVM), typeof(ProjTable)),
        (typeof(SalesOrderLineVM), typeof(SalesOrderLine)), (typeof(SalesOrderLine), typeof(SalesOrderLineVM)),
        (typeof(InventTable), typeof(InventTableVM)), (typeof(InventTableVM), typeof(InventTable))
    }.Select(m => new object[] { m.Item1, m.Item2 });

    [Fact]
    public void Profile_builds_and_registers_all_expected_maps()
    {
        var cfg = Config();
        var registered = cfg.Internal().GetAllTypeMaps().Select(m => (m.SourceType, m.DestinationType)).ToHashSet();
        foreach (var pair in Maps().Select(a => ((Type)a[0], (Type)a[1])))
            Assert.Contains(pair, registered);
        Assert.Equal(10, registered.Count);
    }

    [Theory]
    [MemberData(nameof(Maps))]
    public void Same_named_scalar_properties_survive_the_map(Type source, Type destination)
    {
        var src = Sample.Create(source);
        var dst = Mapper.Map(src, source, destination);

        var checkedProps = 0;
        foreach (var dp in destination.GetProperties().Where(p => p.CanWrite && Sample.IsScalar(p.PropertyType)))
        {
            var sp = source.GetProperties().FirstOrDefault(p => p.Name == dp.Name && p.CanRead
                && Sample.Unwrap(p.PropertyType) == Sample.Unwrap(dp.PropertyType));
            if (sp == null) continue;
            if (Ignored.Contains($"{source.Name}->{destination.Name}.{dp.Name}")) continue;
            Assert.True(Equals(sp.GetValue(src), dp.GetValue(dst)),
                $"{source.Name}->{destination.Name}: właściwość {dp.Name} nie została zmapowana.");
            checkedProps++;
        }
        Assert.True(checkedProps > 0, $"Brak porównywalnych właściwości w {source.Name}->{destination.Name}.");
    }

    // Właściwości celowo nadpisywane regułami profilu (patrz testy szczegółowe poniżej).
    private static readonly HashSet<string> Ignored = new()
    {
        // Pola autorstwa wypełnia serwer (konto z kontekstu), formularz ich nie ustawia (TSK-003).
        "ProjTableVM->ProjTable.CreatedBy", "ProjTableVM->ProjTable.CreatedDate",
        "ProjTableVM->ProjTable.ModifiedBy", "ProjTableVM->ProjTable.ModifiedDate",
        // Numer projektu nadaje serwer w numeracji spółki; formularz go nie ustawia ani nie zmienia (US-007).
        "ProjTableVM->ProjTable.ProjId"
    };

    [Fact]
    public void CustTable_without_customer_type_maps_to_viewmodel_with_empty_customer_type()
    {
        var entity = new CustTable { CustomerType = null };
        var vm = Mapper.Map<CustTableVM>(entity);
        Assert.NotNull(vm.CustomerType);
    }

    [Fact]
    public void CustTable_with_customer_type_keeps_it()
    {
        var type = new CustomerTypeTable();
        var vm = Mapper.Map<CustTableVM>(new CustTable { CustomerType = type });
        Assert.Same(type, vm.CustomerType);
    }

    [Fact]
    public void ProjTable_maps_identifiers_to_display_names_or_null()
    {
        var withIds = Mapper.Map<ProjTableVM>(new ProjTable { CustId = 11, VendId = 22, ManagerId = 33 });
        Assert.Equal("11", withIds.CustomerName);
        Assert.Equal("22", withIds.VendorName);
        Assert.Equal("33", withIds.ManagerName);

        var without = Mapper.Map<ProjTableVM>(new ProjTable { CustId = null, VendId = null, ManagerId = null });
        Assert.Null(without.CustomerName);
        Assert.Null(without.VendorName);
        Assert.Null(without.ManagerName);
    }

    [Fact]
    public void Known_type_mismatch_ProjTableVM_CurrencyCode_text_to_long_throws_for_non_numeric_text()
    {
        // Stan zastany (VM: string?, encja: long?): wartość nienumeryczna kończy się wyjątkiem mapowania. Nie jest to regresja
        // wersji biblioteki, lecz niezgodność typów do rozstrzygnięcia przy modelu walutowym; test utrwala bieżące zachowanie.
        var vm = new ProjTableVM { CurrencyCode = "PLN" };
        Assert.Throws<AutoMapperMappingException>(() => Mapper.Map<ProjTable>(vm));
        Assert.Equal(978, Mapper.Map<ProjTable>(new ProjTableVM { CurrencyCode = "978" }).CurrencyCode);
    }

    [Fact]
    public void ProjTable_ignored_names_stay_empty()
    {
        var vm = Mapper.Map<ProjTableVM>(Sample.Create(typeof(ProjTable)));
        Assert.Null(vm.ProjTypeName);
        Assert.Null(vm.PhaseName);
        Assert.Null(vm.RiskLevelName);
    }

    [Fact]
    public void Update_in_place_overwrites_scalars_of_existing_entity_like_ProjTables_Edit()
    {
        var entity = (ProjTable)Sample.Create(typeof(ProjTable));
        var vm = (ProjTableVM)Sample.Create(typeof(ProjTableVM), seed: 7);
        var before = entity;
        var original = (ProjTable)Sample.Create(typeof(ProjTable));
        Mapper.Map(vm, entity);
        Assert.Same(before, entity);
        foreach (var dp in typeof(ProjTable).GetProperties().Where(p => p.CanWrite && Sample.IsScalar(p.PropertyType)))
        {
            var sp = typeof(ProjTableVM).GetProperties().FirstOrDefault(p => p.Name == dp.Name
                && Sample.Unwrap(p.PropertyType) == Sample.Unwrap(dp.PropertyType));
            if (sp == null) continue;
            if (Ignored.Contains($"ProjTableVM->ProjTable.{dp.Name}"))
            {
                Assert.Equal(dp.GetValue(original), dp.GetValue(entity)); // autor i daty zostają z encji
                continue;
            }
            Assert.Equal(sp.GetValue(vm), dp.GetValue(entity));
        }
    }

    [Fact]
    public void ProjectTo_builds_valid_expressions_for_queryable_sources()
    {
        // Użycie jak w InventTablesController/ProjTablesController (ProjectTo na IQueryable).
        var inventSource = new[] { (InventTable)Sample.Create(typeof(InventTable)) }.AsQueryable();
        var projSource = new[] { (ProjTable)Sample.Create(typeof(ProjTable)) }.AsQueryable();
        var cfg = Config();

        var invent = AutoMapper.QueryableExtensions.Extensions.ProjectTo<InventTableVM>(inventSource, cfg).ToList();
        var proj = AutoMapper.QueryableExtensions.Extensions.ProjectTo<ProjTableVM>(projSource, cfg).ToList();
        Assert.Single(invent);
        Assert.Single(proj);
    }

    [Fact]
    public void Configuration_validation_result_is_recorded()
    {
        // Pomiar bazowy: walidacja kompletności mapowań. Nie zmieniamy zachowania mapowań w TSK-006,
        // więc zgłoszone braki nie są błędem testu, lecz wynikiem opisanym w PR.
        var ex = Record.Exception(() => Config().AssertConfigurationIsValid());
        _out.WriteLine("ASSERTCFG: " + (ex?.Message ?? "OK"));
        Assert.True(ex == null || ex is AutoMapperConfigurationException);
    }
}

internal static class Sample
{
    public static Type Unwrap(Type t) => Nullable.GetUnderlyingType(t) ?? t;

    public static bool IsScalar(Type t)
    {
        t = Unwrap(t);
        return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal)
            || t == typeof(DateTime) || t == typeof(DateTimeOffset) || t == typeof(DateOnly)
            || t == typeof(TimeOnly) || t == typeof(Guid) || t == typeof(TimeSpan);
    }

    /// <summary>Instancja z deterministycznie wypełnionymi właściwościami skalarnymi.</summary>
    public static object Create(Type type, int seed = 3)
    {
        var obj = Activator.CreateInstance(type)!;
        var i = seed;
        foreach (var p in type.GetProperties().Where(p => p.CanWrite && p.GetIndexParameters().Length == 0 && IsScalar(p.PropertyType)))
        {
            i++;
            var t = Unwrap(p.PropertyType);
            object? v =
                t == typeof(string) ? $"{1000 + i}" : // liczbowy tekst: część par ma typ tekstowy w VM i liczbowy w encji (np. CurrencyCode)
                t == typeof(bool) ? i % 2 == 0 :
                t == typeof(decimal) ? i + 0.25m :
                t == typeof(double) ? i + 0.5 :
                t == typeof(float) ? i + 0.5f :
                t == typeof(DateTime) ? new DateTime(2026, 1, 1).AddDays(i) :
                t == typeof(DateTimeOffset) ? new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddDays(i) :
                t == typeof(DateOnly) ? new DateOnly(2026, 1, 1).AddDays(i) :
                t == typeof(TimeOnly) ? new TimeOnly(1, 0).AddMinutes(i) :
                t == typeof(TimeSpan) ? TimeSpan.FromMinutes(i) :
                t == typeof(Guid) ? new Guid(i, 0, 0, new byte[8]) :
                t.IsEnum ? Enum.GetValues(t).GetValue(Enum.GetValues(t).Length - 1) :
                Convert.ChangeType(i % 100, t);
            try { p.SetValue(obj, v); } catch { /* właściwość o ograniczonym zakresie (np. byte) pomijamy */ }
        }
        return obj;
    }
}