using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Models.Domain;

namespace MhkSurginova.Web.Data;

public static class SeedData
{
    public static async Task EnsureSeededAsync(AppDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (await NeedsSchemaResetAsync(dbContext, cancellationToken))
        {
            await dbContext.Database.EnsureDeletedAsync(cancellationToken);
        }

        await dbContext.Database.EnsureCreatedAsync(cancellationToken);

        var categories = await EnsureCategoriesAsync(dbContext, cancellationToken);
        var products = await EnsureProductsAsync(dbContext, categories, cancellationToken);
        var profile = await EnsureAdminProfileAsync(dbContext, cancellationToken);
        var paymentSettings = await EnsurePaymentSettingsAsync(dbContext, cancellationToken);
        await EnsureHeroAppIconsAsync(dbContext, cancellationToken);

        await EnsureProductImagesAsync(dbContext, products, cancellationToken);

        await EnsureOrdersAsync(dbContext, products, profile, paymentSettings, cancellationToken);
    }

    private static async Task EnsureHeroAppIconsAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var definitions = new[]
        {
            new HeroAppIcon
            {
                Name = "WhatsApp",
                PlatformKey = "whatsapp",
                IconUrl = "/images/app-icons/whatsapp.svg",
                LinkUrl = "https://wa.me/",
                AccentColor = "#25D366",
                DisplayOrder = 1,
                IsActive = true
            },
            new HeroAppIcon
            {
                Name = "Facebook",
                PlatformKey = "facebook",
                IconUrl = "/images/app-icons/facebook.svg",
                LinkUrl = "https://www.facebook.com/",
                AccentColor = "#1877F2",
                DisplayOrder = 2,
                IsActive = true
            },
            new HeroAppIcon
            {
                Name = "Instagram",
                PlatformKey = "instagram",
                IconUrl = "/images/app-icons/instagram.svg",
                LinkUrl = "https://www.instagram.com/",
                AccentColor = "#E4405F",
                DisplayOrder = 3,
                IsActive = true
            },
            new HeroAppIcon
            {
                Name = "TikTok",
                PlatformKey = "tiktok",
                IconUrl = "/images/app-icons/tiktok.svg",
                LinkUrl = "https://www.tiktok.com/",
                AccentColor = "#00F2EA",
                DisplayOrder = 4,
                IsActive = true
            },
            new HeroAppIcon
            {
                Name = "X",
                PlatformKey = "x",
                IconUrl = "/images/app-icons/x.svg",
                LinkUrl = "https://x.com/",
                AccentColor = "#111827",
                DisplayOrder = 5,
                IsActive = true
            }
        };

        foreach (var definition in definitions)
        {
            var existing = await dbContext.HeroAppIcons
                .SingleOrDefaultAsync(icon => icon.PlatformKey == definition.PlatformKey, cancellationToken);

            if (existing is null)
            {
                dbContext.HeroAppIcons.Add(definition);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task<bool> NeedsSchemaResetAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        if (!dbContext.Database.IsSqlite())
        {
            return false;
        }

        try
        {
            var connection = dbContext.Database.GetDbConnection();
            var openedHere = false;
            try
            {
                if (connection.State != System.Data.ConnectionState.Open)
                {
                    await connection.OpenAsync(cancellationToken);
                    openedHere = true;
                }

                await using var command = connection.CreateCommand();
                command.CommandText = """
                    SELECT COUNT(1)
                    FROM sqlite_master
                    WHERE type = 'table'
                      AND name IN ('PaymentSettings', 'Notifications', 'Reviews', 'Carts', 'AspNetUsers')
                    """;

                var result = await command.ExecuteScalarAsync(cancellationToken);
                var tableCount = Convert.ToInt32(result);
                return tableCount < 5;
            }
            finally
            {
                if (openedHere)
                {
                    await connection.CloseAsync();
                }
            }
        }
        catch
        {
            return true;
        }
    }

    private static async Task<Dictionary<string, Category>> EnsureCategoriesAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        // === HERO_SLIDER_START ===
        var definitions = new[]
        {
            // === HERO_IMAGE_ORTHOPEDIC ===
            new Category
            {
                RouteKey = "Orthopedic",
                Name = "Orthopedic",
                Headline = "Orthopedic Instruments",
                Summary = "Implants, fixation systems, and trauma tools engineered for reconstructive procedures.",
                HeroDescription = "Precision-engineered solutions for reconstructive, trauma, and spinal procedures with dependable sterile dispatch.",
                ImageUrl = "https://lh3.googleusercontent.com/aida-public/AB6AXuDVf_BYZ_a_NuwxeVWUKP_eFf9vMutQHR3qHq4_s5giatvrv-E4uY_UwZWERK86Xgq1-SBHZtAlHjYf6ep7IwtoPr_i7ItzGjd8D8T1-hufXiXf4Yl9q1XFu9GNAqRkRIElMPcUOOJZjgFN2q22dp16ks1yEYQvKkk6m8O3rwQGyEcJzT-nitixXH1eLvPteR-0zztFZrTpjfqC-ZZMh5JBfa3wpWb_VvhNBK2y4mi46lF6L_TtFC_CxkkiKkuNjfMKKy3J1e6kOto",
                AccentIcon = "orthopedics",
                Featured = true,
                DisplayOrder = 1
            },
            // === HERO_IMAGE_DENTAL ===
            new Category
            {
                RouteKey = "Dental",
                Name = "Dental",
                Headline = "Dental Instruments",
                Summary = "Restorative, extraction, and diagnostic kits built for repeatable chairside precision.",
                HeroDescription = "A premium oral-surgery assortment for clinics that need ergonomic handling and predictable sterilization cycles.",
                ImageUrl = "https://lh3.googleusercontent.com/aida-public/AB6AXuAGP9Z4TIdT9r-EUnx8p_U0f6-HD2Y5jmfzvYip0tkmItMRM5n1v-2r9j2QlxN7cHQT10n3rf92rWpzilmEBc57ZWyrXERp6ZtrasGEdTfsuXdx-C3QDToRlU57Y0Apc4De5CKnDTlSFK3GSsvKmjwx1K1Qc0t6hRQ42qgjWyq1Ri82rMeAsgdK4UV2Su07RoYf5BvOmGtzQiutVrsrxxTACCviVAAsfPbPWpsw-sGqEnG2ckX_VG7PpeXiBqOrwKyEPK5FYahpnBc",
                AccentIcon = "dentistry",
                Featured = true,
                DisplayOrder = 2
            },
            // === HERO_IMAGE_ENT ===
            new Category
            {
                RouteKey = "ENT",
                Name = "ENT",
                Headline = "ENT Instruments",
                Summary = "Microsurgical forceps, laryngeal sets, and sinus-access tools for high-visibility ENT workflows.",
                HeroDescription = "A complete ENT catalog created to close the gap in the original export set while preserving the same clinical design language.",
                ImageUrl = "https://lh3.googleusercontent.com/aida-public/AB6AXuDe8nbogig-TXLZqmEmHw_u0KyO-M4BWke8qu0ObAew9qZ64nc8T7D2o0dVVkvLiDzo9p8nzqOIVwpN7RzOq3pNOvNsHkkCtfNnKVtruF6jpsSBrseSoN6v_Uh0mhY3xEtRFjBYubqe6M0WZ_a49oLoOs1DKLXVg_XnevWwCoGa8jAsR86Xhrimkb4dPIXUxslDPt6kwRuwT6lGE7co37NOoWm1YGddhcOPmnPgmFWr_qUzMy0RWmw12dGwNQPlTGdoPLvJ5NJsxCY",
                AccentIcon = "hearing",
                Featured = true,
                DisplayOrder = 3
            },
            // === HERO_IMAGE_GENERAL ===
            new Category
            {
                RouteKey = "General",
                Name = "General Surgery",
                Headline = "General Surgery",
                Summary = "Core theatre essentials, closure systems, and multi-use instruments for everyday surgical volume.",
                HeroDescription = "Reliable daily instruments for fast-paced operating environments where sterility, comfort, and availability matter.",
                ImageUrl = "https://lh3.googleusercontent.com/aida-public/AB6AXuDkQaL3VPpsCwUUe6RxAUWzCRhyXBRM_Wnh1Ck9gbjPcLb52D0I4F7br_CdqBRmbf9SDY9M3N4zp6kM0TThydhdb6-xuLS9_Emy1lYaICvkglleUaCqTj_u4PXgLTPj4clxbLEhbrsGGw5saIpoVOCqAxhQH8Nfwpu7prlW96T4R8xdjM4lQger1_ouBaQNSry2lHupb2WSX6xFGMMBVv34zT1aevx4eAyR8TcWvA-8NUgYoL4iqV335hWWtKc2ztDD0JCZS_MpC8s",
                AccentIcon = "surgical",
                Featured = true,
                DisplayOrder = 4
            },
            // === HERO_IMAGE_VETERINARY ===
            new Category
            {
                RouteKey = "Veterinary",
                Name = "Veterinary Orthopedic",
                Headline = "Veterinary Orthopedic",
                Summary = "Companion-animal and equine fixation systems, plates, and arthroscopy support instruments.",
                HeroDescription = "A veterinary orthopedic catalog for animal care teams needing the same premium build quality as human-procedure systems.",
                ImageUrl = "https://lh3.googleusercontent.com/aida-public/AB6AXuA7B3dt9igd8sl5MeXbjItWBSzzDgHTIxpE6OJtxUnbgwCRLAX1sF185ZnWMLkfXeWGCuPooBRVsl3C202vuqYKnEEHcftP9_3v6jL3xBrfRSehqcg5kc4Yr-eruG-qplENJB8N71_SkZldQcVjGT4lIRtAclh0JXhMm6lK44tc3FscupN8VOZzadeYUahwdIFBrKgmFnWNJSJ7hfqJAssivmv5gnXVxTaa1yS2CD1M_04cncx1WNsH4jsD48nOTVlO9Rr5uejW2fc",
                AccentIcon = "pets",
                Featured = true,
                DisplayOrder = 5
            }
        };
        // === HERO_SLIDER_END ===

        foreach (var definition in definitions)
        {
            var existing = await dbContext.Categories.SingleOrDefaultAsync(category => category.RouteKey == definition.RouteKey, cancellationToken);
            if (existing is null)
            {
                dbContext.Categories.Add(definition);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return await dbContext.Categories
            .OrderBy(category => category.DisplayOrder)
            .ToDictionaryAsync(category => category.RouteKey, cancellationToken);
    }

    private static async Task<Dictionary<string, Product>> EnsureProductsAsync(
        AppDbContext dbContext,
        IReadOnlyDictionary<string, Category> categories,
        CancellationToken cancellationToken)
    {
        var definitions = new[]
        {
            new ProductSeed("OR-PLATE-001", "titanium-multi-angle-locking-plate", "Titanium Multi-Angle Locking Plate", "Orthopedic", "Precision Ortho Series", "Complex fracture fixation with multi-angle screw angulation and low-profile titanium geometry.", "Designed for complex fixation with anatomical contouring, double-barrier packaging, and rapid sterile dispatch across trauma facilities.", 1420m, 1850m, 14, "Medical Grade Titanium Ti-6Al-4V", "Gamma Irradiated / EO Gas", "510(k) Cleared, ISO 13485 Certified", "Complex trauma repair;Distal femur stabilization;Joint reconstruction support", "Low-profile construct;Anatomical contour;Multi-angle locking;Same-day dispatch", "Single unit sterile tray", 2, true, "https://lh3.googleusercontent.com/aida-public/AB6AXuBX-b-XFcjHl-4Syfp4S4JAr1C-DAC_4WjwARDJMT5s5rKyV8que8T5gWpY97IfnYvRUvWGDD0HOcHowG7bbM7521tqiytpuawY5nSq4WqCWjTTMrVtv0uSzh0kebxt9eDFe6gJwALycTVaebrwxkVDzlHC2KJ847tcWPMB4rTEkzRLJpqthsiXzI_SLG3-8pUthgpHPN3GzciUme1_K58VrThNqEdHOsSc2Xh7A8M4A0PH3MFWCzCItvAySU9c_yYZG35ALrkz_EA"),
            new ProductSeed("OR-DRILL-101", "precision-modular-ortho-drill-g3", "Precision Modular Ortho-Drill G3", "Orthopedic", "Power Tools", "Dual-trigger drill platform with autoclavable brushless motor housing.", "Built for orthopedic teams that need repeatable torque, efficient battery turnover, and premium tactile balance.", 8900m, null, 3, "Aerospace-grade alloy and autoclavable polymer", "Autoclavable modular housing", "CE Mark, ISO 13485", "Spine surgery;Trauma fixation;Arthroscopy prep", "Variable speed control;Quick-swap attachments;Low vibration profile;Sterile wrap ready", "Reusable hard case with attachments", 4, false, "https://lh3.googleusercontent.com/aida-public/AB6AXuDFUY-II5SoSG73nWe1fFfCiC7PvnmlEEugqmulSgvsqwUlsOFCfSKW-WeoDgDSCjIeRHDGWQOCRwjypiCRcAzAdryJz9seGa18uA9-z_6vBNZT421A9xhn8YcpN80LL6W2XksNgWeSz9bVM1yE0QSwzF2iKunTwSV2ehgpPkqJCftfQcdG2wmQ6XkiFUMkkH_B_K03UlHMSCGmGJGR2mqeFhscB1zmCRPkMx6lzUA6V2uMXBwKOSBpg3oDmqUfMJQ1R7TgfMwm4H0"),
            new ProductSeed("OR-SET-240", "basic-fragment-set-stainless", "Basic Fragment Set - Stainless", "Orthopedic", "Surgical Kits", "Comprehensive 42-piece set including retractors and bone-holding forceps.", "A stocked set for busy theatres that want dependable coverage across routine fixation workflows.", 4120m, null, 7, "316L stainless steel", "Steam sterilization compatible", "ISO 13485", "General fixation support;OR startup kit;Emergency trauma trays", "42-piece comprehensive set;Balanced instrument weight;Tray-ready organization;Low-stock alerts enabled", "Reinforced instrument tray", 3, false, "https://lh3.googleusercontent.com/aida-public/AB6AXuAgac9kyDh3owY6G_A4Ac0B169i2CYvaKmV2ITv2ShId4s1lk4IEPRZDV4-lsJKmbSPA8DJv9JTpz3VEQvY8FswNmzlFNkx0OlL1ltPB6ihuCxvutr9kapN7ZBW1iVquAE6FH6UO2xsBBXcpG4NeUXxNW4FD6LLLYlk5o4HuUw8mEWsRQuETDOx_CUySSAPtcuNvOA3_noPZfC26rWQYBhRpgV5rZZicThO0MG3-RXIC3gegVB5Oky3ey8nJJZtYSmXL1uu3bv-9Ns"),
            new ProductSeed("DE-FRC-151", "extraction-forceps-151", "Extraction Forceps 151", "Dental", "Extraction Systems", "Universal mandibular forceps with textured grip and balanced beak geometry.", "A daily driver for oral surgery suites that need controlled force, ergonomic comfort, and easy tray integration.", 265m, 320m, 32, "German stainless steel", "Steam sterilization compatible", "FDA Registered, CE Mark", "Molar extraction;Chairside oral surgery;Restorative removal", "Balanced beak geometry;Textured grip;Reduced hand fatigue;Fast-room turnaround", "Single forceps protective sleeve", 1, true, "https://lh3.googleusercontent.com/aida-public/AB6AXuA5_js58N_ZA7n7fF4WWrgoSZybIokyYrz1YXESxdziIH7Y0HTnmCXvTlaimakSi9ZxOnProY5Hl9N27VwBnMNuVvyWIc312rBFVQAlSRy9dNp-mzWonGL-d2O1ckP_jZURRFYj2dKQpP4Difu2mvONdTiuIGfTEu2NPL1JHmhqxL9PPOZCMQin8E4YPb3LreTCaQqmjNlMUwK8W6pS0mRYAmRi4LiGUU3xJFuKxAjzTpSfKVZxphy_kEXpuaU8Kuij4yahS2aTstI"),
            new ProductSeed("DE-ENDO-210", "nova-endodontic-explorer-set", "Nova Endodontic Explorer Set", "Dental", "Diagnostic Kits", "Slim-profile explorer set for endodontic diagnostics and cavity navigation.", "Engineered for tactile sensitivity and repeatable visibility during precision diagnostic workflows.", 186m, null, 40, "Hardened stainless steel", "Steam sterilization compatible", "ISO 13485", "Endodontic diagnostics;Cavity identification;Fine restorative work", "Slim explorer profile;Anti-glare finish;Tray-configurable;Fast reorder cycle", "Set of 4 in protective roll", 2, false, "https://lh3.googleusercontent.com/aida-public/AB6AXuBSgj9g430wI-v-AdFcdU9KPOvANyKWRMv0PiOb8TqhhPk8HQTudsPHF7vFIzL21aePNSStKEM60x3nhDvQ5D2x9MArbPmDlWIr7kLVktZgksnq4HEWa-yM2GSFgeGDmlbyJ_bkBahC2uCkyLBqWZHZuKOelrfyZB291bZoTbanNz-M_VrGIjMgSGrGfyqvTCQhuxTShYgHXDkH52sNajjiI8zH8RyYTBDuLwSQ18UKwbFehHF2dEdCVMzROpMCruXYjSjVrkS41aY"),
            new ProductSeed("DE-CUR-310", "dental-lux-curette-pro", "Dental Lux Curette Pro", "Dental", "Periodontal Tools", "Precision curette with anti-slip handle for periodontal scaling.", "Ideal for periodontal teams that need consistent tactile control and durable steel retention.", 94m, null, 58, "Medical stainless steel", "Steam sterilization compatible", "CE Mark", "Scaling;Periodontal cleanup;Chairside hygiene programs", "Anti-slip grip;Precision tip;Fast sterilization cycle;Bulk pricing available", "Single unit sterile wrap", 1, false, "https://lh3.googleusercontent.com/aida-public/AB6AXuCJYgeNOZSyzX8ML3c4zkp1pHsTSDa-dEIeLfx7-BgEYwhgbagYDc5DI5uzsp_wzs5bAqAN2S6_sLPc8-2M90q-Vk_C6iX5QZ8NDPx2mKw7ieaUo4y1tNLp22HOuEr2U0rYi_ZQTTXPrJmigcsmNIPLGkuH3Go50InONtr9_vVBFNQtvJ_Hi0aZ5LqB5N6n5qDv_nT2KWYKEk2T40n2O5qHKhtJhvdG5lEKP0ML915_0o6GyDxe8G8BZ_0WnI1n9Iw3wPSJtEtMzDw"),
            new ProductSeed("ENT-FRC-410", "auris-micro-forceps-set", "Auris Micro Forceps Set", "ENT", "Microsurgical Sets", "Micro-forceps assortment tailored for aural and nasal procedures.", "Created as part of the auto-generated ENT expansion to complete the exported catalog with an aligned design style.", 540m, 620m, 18, "Titanium micro-finish steel", "Steam sterilization compatible", "ISO 13485, Hospital QA Approved", "Middle-ear access;Microsurgical ENT procedures;Nasal instrumentation", "Micro-serrated tips;Lightweight handling;ENT tray compatible;Rapid replenishment", "Set of 6 in microsurgical tray", 2, true, "https://lh3.googleusercontent.com/aida-public/AB6AXuDe8nbogig-TXLZqmEmHw_u0KyO-M4BWke8qu0ObAew9qZ64nc8T7D2o0dVVkvLiDzo9p8nzqOIVwpN7RzOq3pNOvNsHkkCtfNnKVtruF6jpsSBrseSoN6v_Uh0mhY3xEtRFjBYubqe6M0WZ_a49oLoOs1DKLXVg_XnevWwCoGa8jAsR86Xhrimkb4dPIXUxslDPt6kwRuwT6lGE7co37NOoWm1YGddhcOPmnPgmFWr_qUzMy0RWmw12dGwNQPlTGdoPLvJ5NJsxCY"),
            new ProductSeed("ENT-LAR-520", "laryngeal-diagnostic-kit", "Laryngeal Diagnostic Kit", "ENT", "Visualization", "Portable laryngeal assessment kit with sterile-ready accessory tray.", "A clinic-ready system for fast diagnostic turnover, documentation, and airway assessment.", 1280m, null, 9, "High-density polymer and stainless steel", "Low-temp sterilization accessories", "CE Mark, ISO 13485", "Airway diagnostics;Pre-op ENT screening;Mobile consultations", "Portable assessment kit;Accessory tray included;Cold-chain packaging option;Premium optics housing", "Hard case with sterile accessories", 5, false, "https://lh3.googleusercontent.com/aida-public/AB6AXuCqsN9mmTXJ5Jp3vdxX0M7sGR316sBNacW4KKp4qIPO_SVF1ZHVax3t5-cm9cQTmADEfKnEq4R9S0g1vcQarxcuiMipVGsCHpbmuWZ1KP1T3Ra-jwCySQzaAovyubd3dCVSY_EAupnR8yklxi5Mo4gvbiqN_bL8w0sABzUnapEv510T50pWzdAsdwyocyCLCx7uyN5NVfVcqZLDrEdwoMWUz_LbpXNLBaM_2Vu88WL199PONPfBVB7NdrM-VjfkKtUQkRMmNvNP6co"),
            new ProductSeed("ENT-SIN-630", "sinus-elevation-cannula", "Sinus Elevation Cannula", "ENT", "Sinus Access", "Fine-channel cannula for controlled sinus elevation and irrigation support.", "Built for clean flow control, procedural consistency, and quick sterile rotation.", 210m, null, 25, "Surgical stainless steel", "Steam sterilization compatible", "Hospital QA Approved", "Sinus irrigation;ENT access support;Procedure packs", "Fine-channel control;Slip-resistant handle;Procurement pack option;Low handling fatigue", "Single unit or case packs", 2, false, "https://lh3.googleusercontent.com/aida-public/AB6AXuB2d-jGpb570J7CbWowC0uFhgYJl5JOu-EGY99J42dfRH0H2ls6WcfNKIUC60yTVqQYCTXAbY349ypCcQ-qQC9LqUQIB6fDQ7W_Z45eGT9_xl_jCqFF2jNtjk7FjLoI1SVC_wiSUHfduiXKAX7ZLY_yWsnAsoQkUVac86venL3co69IXJ3v5S8SuygUscTy7J8RKfBG_1kqFcc2HEtn7GWPZnH6q3ulvznede8JNk2SGjjkEV16POndT6W1w6TKNY4EkVOiz5coju8"),
            new ProductSeed("GS-MAYO-701", "mayo-hegar-needle-holder", "Mayo-Hegar Needle Holder", "General", "Closure Systems", "Trusted needle holder with smooth lock engagement for daily closure routines.", "One of the original exported detail pages, refit into the shared commerce flow with structured inventory and tracking.", 118m, 152m, 66, "316L stainless steel", "Steam sterilization compatible", "FDA Registered, ISO 13485", "Suturing;General closure;Procedure trays", "Reliable ratchet lock;Balanced jaw tension;Tray-ready format;Fast picking from inventory", "Single unit sterile pouch", 1, true, "https://lh3.googleusercontent.com/aida-public/AB6AXuBptjBHhuw2FoPhrSchAc4X5hm0vRN15ifWELWQJzCLBlUPodiLlWkFu5nmQTA3wHG0oFSl3rrIfHOPCBtGOEInS7riOCD-_BgXdMTC3ZfjwimIwqWsylB33AEypwuyEGr5x9MyuAEPZsCiZg5PxhNEdHh4AOj5pSvwZ2MfZ79QSXEPI9RCyWMAVZLc0d4T0aWQLoSD88rbdBCq4R1Y9vMzHjnBNKp27CoEpmWiOaxi6wvHp2Vtbc7E37HK8iXMg9ii3PkoaeZEK24"),
            new ProductSeed("GS-SHIELD-805", "surgishield-xl", "SurgiShield XL", "General", "Barrier Protection", "Medical-grade barrier system for clean field protection and sterile organization.", "Pulled from the original exported product detail and connected into the live cart, checkout, and inventory flow.", 412m, 445m, 24, "Medical-grade polymer composite", "Pre-sterilized single use", "Hospital QA Approved, CE Mark", "Barrier management;Field protection;Sterile prep", "Bulk eligible;Single-use sterile format;Fast shipping;High-demand item", "Case of 10 sterile units", 2, true, "https://lh3.googleusercontent.com/aida-public/AB6AXuCVOBPSxMWuBI377eGsCNqBDU1ywm4lMyCUwZNQU9BGuv0cwlnGC5be6hKi-v5BPNGO2rYbHkma2niQ5TDQeEaWF2iS63MGkjbW_GIY8OfX-0cmTOnfCqQYH8Prz-CtR1Nakd8gZaMBv1FOe6CL-hCrjz3cwksKDuhQiNgCzWcxdK_-IUBwWP6ModuZZv_yjerqaJFD1Vl5hxmoLNup8TLGhEBm0wzdlbFuzYpEXoSz3Z73sTyBxfsLkEOv1Bn-Svo83WpR1N9v0Cw"),
            new ProductSeed("GS-SCALP-911", "nova-scalpel-x1", "Nova Scalpel X1", "General", "Cutting Instruments", "Diamond-like coated scalpel optimized for extended precision across repeated incisions.", "Featured on the exported homepage and now available as a structured product record with procurement history.", 156m, 184m, 41, "Tungsten carbide reinforced steel", "Gamma sterilized", "ISO 13485, Surgical QA Approved", "Precision cutting;General surgery;Procedure kits", "Extended edge retention;Weighted grip;Recyclable steel;Featured product", "Single instrument sterile pouch", 2, false, "https://lh3.googleusercontent.com/aida-public/AB6AXuD3jEL1ywxVIk_bSEurMAk4wC73IzclrK51nZuyCuy-lLQ9TzHI0mC1lSC1pffUMGnZohKzCR43xTG1hJk-Eeb_lWPwWrtJIbe4K7YL98xTDP7eLzh-615rvEawd2b_L0M0LQqec0PlEKqrq78DJrIAoANXOE1l6V8Vxq5cW5zaoJ-mDIC6ALmFYdu-TN_BVTB9rmLao7sYdG5oxoRj5K5_ESY8eOUTLfuSR6SehfG65fjZkYL1_gqAXOV9OubpjmrCXeKBX8wF3zA"),
            new ProductSeed("VT-PLATE-880", "vet-plate-lcp-system", "Vet Plate LCP System", "Veterinary", "Veterinary Fixation", "Veterinary locking plate platform for companion-animal orthopedic repair.", "A direct adaptation of the exported veterinary detail page with live inventory and order linkage.", 980m, 1120m, 11, "Titanium alloy", "EO gas sterilization", "Veterinary QA Approved, ISO 13485", "Canine orthopedic repair;Veterinary trauma;Specialty animal surgery", "Companion-animal sizing;Inventory monitored;Sterile dispatch;Case-friendly packaging", "Sterile tray with sizing chart", 3, true, "https://lh3.googleusercontent.com/aida-public/AB6AXuBX-b-XFcjHl-4Syfp4S4JAr1C-DAC_4WjwARDJMT5s5rKyV8que8T5gWpY97IfnYvRUvWGDD0HOcHowG7bbM7521tqiytpuawY5nSq4WqCWjTTMrVtv0uSzh0kebxt9eDFe6gJwALycTVaebrwxkVDzlHC2KJ847tcWPMB4rTEkzRLJpqthsiXzI_SLG3-8pUthgpHPN3GzciUme1_K58VrThNqEdHOsSc2Xh7A8M4A0PH3MFWCzCItvAySU9c_yYZG35ALrkz_EA"),
            new ProductSeed("VT-TROCAR-903", "equine-arthroscopy-trocar", "Equine Arthroscopy Trocar", "Veterinary", "Specialty Access", "Heavy-duty trocar system designed for equine arthroscopy access and instrument stability.", "Optimized for veterinary centers handling large-animal procedures with stringent sterilization needs.", 645m, null, 8, "316L stainless steel", "Steam sterilization compatible", "Veterinary QA Approved", "Equine arthroscopy;Large-animal specialty procedures;Veterinary packs", "Large-animal profile;Stable grip;Reusable tray set;Fast regional dispatch", "Reusable tray system", 4, false, "https://lh3.googleusercontent.com/aida-public/AB6AXuA7B3dt9igd8sl5MeXbjItWBSzzDgHTIxpE6OJtxUnbgwCRLAX1sF185ZnWMLkfXeWGCuPooBRVsl3C202vuqYKnEEHcftP9_3v6jL3xBrfRSehqcg5kc4Yr-eruG-qplENJB8N71_SkZldQcVjGT4lIRtAclh0JXhMm6lK44tc3FscupN8VOZzadeYUahwdIFBrKgmFnWNJSJ7hfqJAssivmv5gnXVxTaa1yS2CD1M_04cncx1WNsH4jsD48nOTVlO9Rr5uejW2fc"),
            new ProductSeed("VT-SCREW-915", "canine-locking-screw-system", "Canine Locking Screw System", "Veterinary", "Fixation Hardware", "Multi-size locking screw pack calibrated for canine orthopedic repair programs.", "Supports veterinary implant workflows with consistent sizing, storage, and reorder thresholds.", 185m, null, 52, "Titanium alloy", "EO gas sterilization", "Veterinary QA Approved", "Canine repair;Fracture fixation;Veterinary implant support", "Multi-size pack;Fast reordering;Low-stock monitoring;Bulk-friendly", "Pack of 12 screws", 2, false, "https://lh3.googleusercontent.com/aida-public/AB6AXuAmplCaIxYOWlOGDD_7YVwVBykfsbRRhqHrHjYS478V6NIs3-lT1XEqyiICbStbDbRnG4m6fMtZsUJI0FFk453uZnGisGzPQa21sIg8a7kv_TYA7BXzmfY_oSYKKSfdFs0_OwJSGQlY-iGUCSc-SF8NmOSOkj6uHBoDgMAWgAzNcMciITLFxb_n0RvQjoCRg_lMCk271dshkLqZAfqLmH_ZSScRh7ShyGEVGhPLD7R04JdMZhR1qp5ZbAT5JtbyZKTN33D728ZZFRU")
        };


        var orthopedicDefinitions = new[]
        {
            new ProductSeed("OR-BLVR-001", "ring-handle-hohmann-bone-lever", "Ring Handle Hohmann Bone Lever", "Orthopedic", "Orthopedic", "Single-piece stainless steel bone lever for controlled retraction during orthopedic exposure. Designed with a ring handle for secure grip and steady leverage.", "The Ring Handle Hohmann Bone Lever is used to retract soft tissue and assist bone exposure during fracture fixation, joint procedures, and reconstructive orthopedic surgery. Its smooth, rounded working end helps reduce tissue trauma while the elongated shaft provides controlled reach in deep operative fields.", 86m, 112m, 25, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable surgical instrument manufactured for orthopedic operating room workflows.", "Bone exposure;Soft tissue retraction;Fracture fixation support;Joint reconstruction procedures", "Ring handle grip;Smooth atraumatic profile;Balanced leverage;Reusable stainless steel construction", "Single reusable instrument in protective packaging", 2, false, "/images/orthopedic/ring-handle-hohmann-bone-lever.png"),
            new ProductSeed("OR-ELEV-002", "orthopedic-hooked-periosteal-elevator", "Orthopedic Hooked Periosteal Elevator", "Orthopedic", "Orthopedic", "Long stainless steel periosteal elevator with a hooked working end for controlled tissue elevation. Suitable for orthopedic access and bone surface preparation.", "The Orthopedic Hooked Periosteal Elevator is designed for separating periosteum and soft tissue from bone with controlled precision. Its elongated handle and slim working profile support access in trauma, reconstructive, and general orthopedic procedures.", 74m, null, 30, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable surgical instrument suitable for standard hospital sterilization cycles.", "Periosteal elevation;Bone surface preparation;Orthopedic exposure;Trauma surgery support", "Hooked tip;Long balanced handle;Smooth polished finish;Controlled tissue elevation", "Single reusable instrument in protective packaging", 2, false, "/images/orthopedic/orthopedic-hooked-periosteal-elevator.png"),
            new ProductSeed("OR-RONG-003", "double-action-bone-rongeur-forceps", "Double Action Bone Rongeur Forceps", "Orthopedic", "Orthopedic", "Heavy-duty orthopedic rongeur with narrow jaw profile and serrated handle grip. Built for controlled bone trimming and removal.", "The Double Action Bone Rongeur Forceps provide strong cutting performance for shaping and removing small bone fragments during orthopedic procedures. The spring-action handle, narrow jaws, and serrated grip support controlled handling in demanding surgical environments.", 168m, 205m, 18, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable orthopedic cutting instrument for professional surgical use.", "Bone trimming;Fragment removal;Spine exposure support;Trauma and reconstructive surgery", "Double action mechanism;Narrow jaw design;Serrated handle grip;High cutting control", "Single reusable forceps in protective packaging", 3, true, "/images/orthopedic/double-action-bone-rongeur-forceps.png"),
            new ProductSeed("OR-SPRD-004", "adjustable-orthopedic-lamina-spreader", "Adjustable Orthopedic Lamina Spreader", "Orthopedic", "Orthopedic", "Ratchet-style orthopedic spreader for controlled separation during bone and spinal exposure. Designed with adjustable arms and secure locking action.", "The Adjustable Orthopedic Lamina Spreader is used to maintain controlled separation of bone structures or operative spaces during orthopedic and spine procedures. Its stainless steel construction, ratcheted adjustment bar, and locking handle provide stable positioning throughout the procedure.", 214m, null, 12, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable orthopedic instrument designed for sterile surgical environments.", "Spinal exposure;Bone separation;Orthopedic reconstruction;Controlled operative field expansion", "Adjustable ratchet bar;Stable locking handle;Rigid stainless steel frame;Controlled spreading force", "Single reusable instrument in reinforced protective packaging", 4, true, "/images/orthopedic/adjustable-orthopedic-lamina-spreader.png"),
            new ProductSeed("OR-CUTR-005", "compound-action-bone-cutting-forceps", "Compound Action Bone Cutting Forceps", "Orthopedic", "Orthopedic", "Compound-action orthopedic cutter with angled jaws for powerful bone cutting control. Serrated handle detail supports secure handling.", "The Compound Action Bone Cutting Forceps are engineered for cutting and contouring bone during orthopedic trauma and reconstructive procedures. The multi-joint action increases mechanical advantage while the angled jaw profile supports access around complex anatomy.", 226m, null, 10, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable orthopedic cutting instrument intended for professional surgical workflows.", "Bone cutting;Bone contouring;Trauma repair;Orthopedic reconstruction", "Compound action leverage;Angled cutting jaws;Secure handle grip;Polished stainless steel finish", "Single reusable forceps in protective packaging", 4, true, "/images/orthopedic/compound-action-bone-cutting-forceps.png"),
            new ProductSeed("OR-OSTE-006", "serrated-tip-orthopedic-osteotome", "Serrated Tip Orthopedic Osteotome", "Orthopedic", "Orthopedic", "Wide orthopedic osteotome with serrated tip detail for controlled bone work. Designed for dependable handling and repeat sterilization.", "The Serrated Tip Orthopedic Osteotome supports controlled bone cutting, shaping, and preparation in orthopedic procedures. Its broad handle, polished shaft, and tip configuration provide stability during precise manual bone work.", 92m, 118m, 28, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable orthopedic hand instrument compatible with standard sterilization protocols.", "Bone shaping;Cortical bone preparation;Trauma surgery;Joint reconstruction support", "Serrated tip option;Wide working profile;Balanced handle;Reusable stainless steel build", "Single reusable instrument in protective packaging", 2, false, "/images/orthopedic/serrated-tip-orthopedic-osteotome.png"),
            new ProductSeed("OR-RONG-007", "serrated-jaw-bone-rongeur", "Serrated Jaw Bone Rongeur", "Orthopedic", "Orthopedic", "Premium stainless steel rongeur with serrated jaw detail for precise grip and bone removal. Designed for controlled orthopedic cutting.", "The Serrated Jaw Bone Rongeur is a reusable orthopedic instrument designed for removing bone fragments and contouring small bone edges. The serrated jaw provides reliable purchase while the spring handle supports repeatable control during fine bone work.", 178m, 219m, 16, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable surgical rongeur designed for orthopedic theatre use.", "Bone fragment removal;Bone edge contouring;Trauma procedures;Spine and joint exposure", "Serrated jaw;Spring handle action;Premium stainless steel;Precise grip and control", "Single reusable forceps in protective packaging", 3, true, "/images/orthopedic/serrated-jaw-bone-rongeur.png"),
            new ProductSeed("OR-RETR-008", "ergonomic-orthopedic-bone-retractor", "Ergonomic Orthopedic Bone Retractor", "Orthopedic", "Orthopedic", "Flat orthopedic retractor with ergonomic dual-hole handle for controlled exposure. Suitable for bone and soft tissue retraction.", "The Ergonomic Orthopedic Bone Retractor is designed to maintain clear access around bone and soft tissue during orthopedic procedures. The broad shaft and dual-hole handle support comfortable grip, instrument control, and repeated sterile processing.", 82m, null, 35, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable orthopedic retractor suitable for sterile surgical instrument trays.", "Soft tissue retraction;Bone exposure;Orthopedic trauma;Joint surgery preparation", "Ergonomic dual-hole handle;Flat working blade;Stable retraction;Reusable polished finish", "Single reusable instrument in protective packaging", 2, false, "/images/orthopedic/ergonomic-orthopedic-bone-retractor.png"),
            new ProductSeed("OR-HOLD-009", "serrated-jaw-bone-holding-forceps", "Serrated Jaw Bone Holding Forceps", "Orthopedic", "Orthopedic", "Orthopedic bone holding forceps with serrated jaws and fine tip control. Designed for firm grasping during fracture handling.", "The Serrated Jaw Bone Holding Forceps are used to grip, stabilize, and manipulate bone fragments during orthopedic trauma and reconstructive procedures. The fine serrated jaws provide reliable hold while the spring-assisted handle supports precise surgical control.", 198m, 239m, 14, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable orthopedic grasping instrument for professional operating room use.", "Bone fragment stabilization;Fracture reduction;Orthopedic trauma repair;Precision gripping", "Serrated jaw grip;Fine tip control;Spring-assisted action;Durable stainless steel construction", "Single reusable forceps in protective packaging", 3, true, "/images/orthopedic/serrated-jaw-bone-holding-forceps.png"),
            new ProductSeed("OR-RETR-010", "curved-tip-bone-retractor", "Curved Tip Bone Retractor", "Orthopedic", "Orthopedic", "Stainless steel orthopedic retractor with curved tip profile for controlled tissue and bone exposure. Available in small, medium, and large tip styles.", "The Curved Tip Bone Retractor is designed for controlled retraction around bone structures during orthopedic procedures. Its curved working end improves access and visibility while the dual-hole handle supports ergonomic handling and stable placement.", 88m, null, 32, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable orthopedic retractor compatible with routine hospital sterilization cycles.", "Bone exposure;Soft tissue retraction;Trauma surgery;Reconstructive orthopedic procedures", "Curved tip profile;Ergonomic handle;Multiple tip sizes;Polished reusable finish", "Single reusable instrument in protective packaging", 2, false, "/images/orthopedic/curved-tip-bone-retractor.png"),
            new ProductSeed("OR-ELEV-011", "double-ended-orthopedic-elevator", "Double Ended Orthopedic Elevator", "Orthopedic", "Orthopedic", "Double-ended stainless steel elevator with flat and curved working profiles. Designed for accurate periosteal elevation and tissue control.", "The Double Ended Orthopedic Elevator provides two working ends for periosteal elevation, tissue separation, and bone surface preparation. Its central serrated grip improves tactile control while the flat, curved, and tapered profile options support versatile orthopedic use.", 96m, 124m, 24, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable orthopedic hand instrument designed for sterile surgical trays.", "Periosteal elevation;Tissue separation;Bone preparation;Orthopedic exposure", "Double-ended design;Serrated center grip;Flat and curved profiles;Durable reusable steel", "Single reusable instrument in protective packaging", 2, false, "/images/orthopedic/double-ended-orthopedic-elevator.png"),
            new ProductSeed("OR-RETR-012", "curved-tip-bone-retractor-set", "Curved Tip Bone Retractor Set", "Orthopedic", "Orthopedic", "Three-piece orthopedic retractor set with small, medium, and large curved tip profiles. Built for controlled exposure across varied procedure depths.", "The Curved Tip Bone Retractor Set includes multiple retractor sizes for orthopedic exposure, soft tissue control, and bone access. Each instrument features a polished stainless steel shaft and ergonomic dual-hole handle for dependable surgical handling.", 185m, 225m, 15, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable orthopedic instrument set suitable for hospital sterilization and tray assembly.", "Orthopedic exposure;Soft tissue retraction;Bone access;Trauma and reconstructive procedures", "Three size set;Small, medium, and large curved tips;Ergonomic handles;Reusable tray-ready design", "Set of 3 reusable instruments in protective packaging", 3, true, "/images/orthopedic/curved-tip-bone-retractor-set.png"),
            new ProductSeed("OR-RONG-013", "angled-orthopedic-bone-rongeur", "Angled Orthopedic Bone Rongeur", "Orthopedic", "Orthopedic", "Angled orthopedic rongeur with ergonomic ring handles for strong controlled bone removal. Designed for precision access in confined fields.", "The Angled Orthopedic Bone Rongeur is used for removing and contouring bone during orthopedic and reconstructive surgery. Its angled jaw design supports improved approach around anatomy, while the ring handle frame provides secure control and leverage.", 232m, null, 9, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable orthopedic cutting instrument manufactured for sterile operating room use.", "Bone removal;Bone contouring;Trauma surgery;Joint and reconstructive procedures", "Angled jaw profile;Ring handle control;Strong cutting action;Reusable stainless steel construction", "Single reusable rongeur in protective packaging", 4, true, "/images/orthopedic/angled-orthopedic-bone-rongeur.png"),
            new ProductSeed("OR-CURE-014", "dual-oval-loop-bone-curette", "Dual Oval Loop Bone Curette", "Orthopedic", "Orthopedic", "Double-ended orthopedic bone curette with dual oval loops for precise scraping and tissue removal. Offered for fine to large cavity preparation.", "The Dual Oval Loop Bone Curette is designed for controlled curettage, bone cavity preparation, and removal of soft tissue or debris from orthopedic sites. Its dual loop ends and serrated central grip provide accuracy, stability, and multiple working size options.", 118m, 146m, 22, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable orthopedic curette compatible with standard surgical sterilization protocols.", "Bone curettage;Cavity preparation;Tissue removal;Orthopedic reconstruction support", "Dual oval loops;Multiple working sizes;Central serrated grip;Precise application control", "Single reusable instrument in protective packaging", 2, false, "/images/orthopedic/dual-oval-loop-bone-curette.png"),
            new ProductSeed("OR-RETR-015", "ergonomic-wide-bone-retractor", "Ergonomic Wide Bone Retractor", "Orthopedic", "Orthopedic", "Wide orthopedic retractor with ergonomic dual-hole handle and polished stainless steel body. Designed for stable exposure and controlled handling.", "The Ergonomic Wide Bone Retractor provides reliable retraction during orthopedic procedures requiring broad exposure of bone and surrounding soft tissue. Its wide working blade, elongated shaft, and dual-hole handle support comfort, control, and repeatable sterilization.", 84m, null, 34, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable orthopedic retractor designed for sterile surgical instrument workflows.", "Wide field retraction;Bone exposure;Soft tissue control;Orthopedic trauma procedures", "Wide blade profile;Ergonomic dual-hole handle;Stable retraction;Reusable polished steel finish", "Single reusable instrument in protective packaging", 2, false, "/images/orthopedic/ergonomic-wide-bone-retractor.png")
        };

        var dentalDefinitions = new[]
        {
            new ProductSeed("DE-KERR-401", "dental-kerrison-rongeur", "Dental Kerrison Rongeur", "Dental", "Dental", "Precision stainless steel rongeur for controlled removal of dense tissue and small bone margins in oral surgical procedures. Knurled handling surfaces support accurate force delivery.", "The Dental Kerrison Rongeur is designed for oral and maxillofacial workflows that require controlled trimming of bone edges, interproximal access, or preparation around surgical sites. Its screw-driven action and textured grip provide stable handling, repeatable performance, and dependable sterilization compatibility.", 248m, 289m, 11, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable dental surgical instrument for oral and maxillofacial clinical workflows.", "Oral surgery;Small bone trimming;Maxillofacial access;Dental surgical site preparation", "Kerrison-style cutting action;Knurled grip;Controlled bite profile;Reusable stainless steel construction", "Single reusable instrument in protective packaging", 4, true, "/images/dental/dental-kerrison-rongeur.jpeg"),
            new ProductSeed("DE-FORC-402", "curved-dental-tissue-forceps", "Curved Dental Tissue Forceps", "Dental", "Dental", "Curved serrated tissue forceps for controlled grasping during dental and oral surgery procedures. Slim angled tips support visibility in confined working areas.", "The Curved Dental Tissue Forceps are used for atraumatic handling of soft tissue, cotton materials, and small surgical items during dental procedures. The angled profile improves access around posterior regions while the serrated tips help maintain a secure, precise grip.", 54m, null, 42, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable dental forceps compatible with standard sterilization cycles.", "Soft tissue handling;Oral surgery;Posterior access;Dental dressing placement", "Curved angled tips;Fine serrations;Textured grip zone;Slim clinical profile", "Single reusable forceps in protective packaging", 2, false, "/images/dental/curved-dental-tissue-forceps.jpeg"),
            new ProductSeed("DE-ELEV-403", "dental-bone-elevator", "Dental Bone Elevator", "Dental", "Dental", "Stainless steel dental elevator with rounded working end for controlled elevation and bone manipulation. Balanced handle supports steady clinical pressure.", "The Dental Bone Elevator is intended for oral surgical exposure, periosteal reflection, and controlled elevation around tooth or bone structures. Its rounded working end assists tissue separation while the grooved handle improves grip during precision dental procedures.", 82m, 105m, 28, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable dental elevator designed for clinical oral surgery trays.", "Periosteal elevation;Bone manipulation;Tooth extraction support;Oral surgical exposure", "Rounded elevator end;Grooved handle;Balanced shaft;Polished reusable finish", "Single reusable instrument in protective packaging", 2, false, "/images/dental/dental-bone-elevator.jpeg"),
            new ProductSeed("DE-CURE-404", "double-ended-bone-curette", "Double Ended Dental Bone Curette", "Dental", "Dental", "Double-ended curette with rounded spoon tips for accurate debridement and cavity preparation. Designed for clean control in dental surgical fields.", "The Double Ended Dental Bone Curette supports removal of soft tissue, granulation tissue, and debris from extraction sockets or surgical cavities. Its paired spoon ends and textured handle allow controlled scraping, improved tactile feedback, and repeated sterilization.", 68m, null, 36, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable dental curette suitable for routine clinical sterilization protocols.", "Socket debridement;Cavity preparation;Granulation tissue removal;Oral surgery support", "Double-ended spoon tips;Textured handle;Precise scraping control;Reusable surgical steel", "Single reusable instrument in protective packaging", 2, false, "/images/dental/double-ended-bone-curette.jpeg"),
            new ProductSeed("DE-KNIFE-405", "dental-bone-knife", "Dental Bone Knife", "Dental", "Dental", "Wood-handle dental bone knife with stainless cutting blade for controlled shaping and trimming. Ergonomic handle supports comfort during oral surgical work.", "The Dental Bone Knife is used for precise contouring, trimming, and shaping in dental surgical procedures where controlled manual cutting is required. Its polished blade and contoured handle provide stable control for oral surgery and prosthetic preparation workflows.", 74m, 96m, 22, "Surgical stainless steel blade with finished wood handle", "Steam sterilization compatible where handle protocol permits", "Reusable dental cutting instrument intended for professional clinical use.", "Bone contouring;Dental surgical trimming;Prosthetic preparation;Oral surgery support", "Sharp stainless blade;Wood grip handle;Balanced cutting profile;Controlled manual shaping", "Single reusable instrument in protective packaging", 3, false, "/images/dental/dental-bone-knife.jpeg"),
            new ProductSeed("DE-HOLD-406", "dental-bone-holding-forceps-locking", "Locking Dental Bone Holding Forceps", "Dental", "Dental", "Adjustable locking forceps for secure stabilization of bone fragments during oral and maxillofacial procedures. Screw mechanism supports controlled closing pressure.", "The Locking Dental Bone Holding Forceps are designed to hold and stabilize small bone segments during oral surgery, implant site preparation, and maxillofacial procedures. The locking screw provides controlled fixation while the stainless steel body supports durability and repeat processing.", 214m, 255m, 12, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable dental surgical forceps for bone stabilization workflows.", "Bone fragment stabilization;Oral surgery;Implant site preparation;Maxillofacial procedures", "Locking screw mechanism;Secure holding jaws;Ergonomic frame;Reusable stainless steel construction", "Single reusable forceps in protective packaging", 4, true, "/images/dental/dental-bone-holding-forceps-locking.jpeg"),
            new ProductSeed("DE-PERI-407", "periosteal-elevator-wood-handle", "Wood Handle Periosteal Elevator", "Dental", "Dental", "Wood-handle periosteal elevator with smooth stainless working end for controlled reflection. Designed for comfortable grip and reliable access.", "The Wood Handle Periosteal Elevator is used to reflect gingival tissue and periosteum during dental extractions, flap procedures, and oral surgical access. Its shaped handle supports controlled pressure while the rounded tip assists atraumatic tissue separation.", 62m, null, 31, "Surgical stainless steel with finished wood handle", "Steam sterilization compatible where handle protocol permits", "Reusable dental elevator intended for professional oral surgery workflows.", "Periosteal reflection;Flap elevation;Tooth extraction support;Oral surgical access", "Wood handle grip;Rounded elevator tip;Smooth working surface;Balanced clinical control", "Single reusable instrument in protective packaging", 2, false, "/images/dental/periosteal-elevator-wood-handle.jpeg"),
            new ProductSeed("DE-FORC-408", "serrated-dressing-forceps", "Serrated Dental Dressing Forceps", "Dental", "Dental", "Straight serrated dental forceps for secure handling of dressing materials and small clinical items. Textured grip improves control during chairside procedures.", "The Serrated Dental Dressing Forceps are used for placement and retrieval of cotton rolls, dressings, gauze, and small items during dental treatment. The serrated tips provide stable grip while the straight profile offers familiar handling across routine clinical workflows.", 42m, null, 48, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable dental forceps for chairside and surgical tray use.", "Dressing placement;Cotton handling;Operative dentistry;Oral surgery support", "Straight serrated tips;Textured handle;Slim profile;Reusable stainless steel finish", "Single reusable forceps in protective packaging", 1, false, "/images/dental/serrated-dressing-forceps.jpeg"),
            new ProductSeed("DE-HOLD-409", "round-frame-bone-holding-forceps", "Round Frame Dental Bone Holding Forceps", "Dental", "Dental", "Round-frame locking forceps for secure bone holding in dental surgical procedures. Adjustable screw action supports controlled grip and stability.", "The Round Frame Dental Bone Holding Forceps help stabilize small bone fragments, graft material, or surgical components during oral and maxillofacial procedures. The round frame design gives controlled closing force while maintaining visibility around the working site.", 226m, 268m, 10, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable dental surgical forceps for controlled bone holding.", "Bone holding;Graft stabilization;Oral surgery;Maxillofacial support procedures", "Round frame design;Adjustable locking screw;Secure jaw control;Polished reusable construction", "Single reusable forceps in protective packaging", 4, true, "/images/dental/round-frame-bone-holding-forceps.jpeg"),
            new ProductSeed("DE-EXPL-410", "double-ended-dental-explorer", "Double Ended Dental Explorer", "Dental", "Dental", "Double-ended explorer for diagnostic probing, caries detection, and margin inspection. Fine angled tips support tactile feedback and accurate examination.", "The Double Ended Dental Explorer is used for routine diagnosis, detection of calculus or caries, and inspection of restoration margins. Its slim working ends and balanced handle allow clinicians to examine confined areas with controlled tactile sensitivity.", 38m, null, 60, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable diagnostic dental instrument compatible with standard clinical trays.", "Caries detection;Margin inspection;Diagnostic probing;Restorative examination", "Double-ended design;Fine angled tips;Textured handle;High tactile sensitivity", "Single reusable instrument in protective packaging", 1, false, "/images/dental/double-ended-dental-explorer.jpeg"),
            new ProductSeed("DE-PLIR-411", "dental-cutting-pliers", "Dental Cutting Pliers", "Dental", "Dental", "Sharp-edged dental cutting pliers for clean trimming and adjustment of wires or small dental materials. Ergonomic handles provide stable control.", "The Dental Cutting Pliers are designed for controlled cutting of orthodontic wire, small components, and dental materials during laboratory or chairside adjustment. Precision cutting edges and balanced handle geometry support clean results with repeatable accuracy.", 92m, 118m, 26, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable dental pliers designed for professional dental and orthodontic workflows.", "Orthodontic wire cutting;Dental material trimming;Chairside adjustment;Laboratory support", "Sharp cutting edges;Ergonomic handles;Stable grip;Reusable stainless construction", "Single reusable pliers in protective packaging", 2, false, "/images/dental/dental-cutting-pliers.jpeg"),
            new ProductSeed("DE-CARR-412", "angled-amalgam-carrier", "Angled Dental Amalgam Carrier", "Dental", "Dental", "Angled carrier instrument for controlled dosage and placement of restorative material. Smooth plunger mechanism supports accurate flow and access.", "The Angled Dental Amalgam Carrier is used to transport and deliver restorative material into prepared cavities with improved reach and control. Its angled working end enhances access to posterior areas while the plunger system supports consistent placement.", 78m, null, 34, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable dental restorative instrument suitable for clinical sterilization cycles.", "Restorative material placement;Posterior cavity access;Operative dentistry;Amalgam delivery", "Angled delivery tip;Smooth plunger action;Controlled dosage;Knurled handling rings", "Single reusable instrument in protective packaging", 2, false, "/images/dental/angled-amalgam-carrier.jpeg"),
            new ProductSeed("DE-MIRR-413", "front-surface-mouth-mirror", "Front Surface Dental Mouth Mirror", "Dental", "Dental", "Front-surface dental mirror for clear intraoral visibility and accurate inspection. Stainless handle supports dependable chairside control.", "The Front Surface Dental Mouth Mirror provides indirect vision, illumination reflection, and soft tissue retraction during diagnostic and operative dentistry. Its reflective surface is designed for clear inspection while the handle supports comfortable, repeatable use.", 32m, null, 70, "Premium surgical stainless steel with front-surface mirror", "Steam sterilization compatible", "Reusable dental mirror for routine examination and operative procedures.", "Intraoral inspection;Indirect vision;Soft tissue retraction;Diagnostic dentistry", "Clear mirror visibility;Slim handle;Comfortable grip;Reusable clinical design", "Single reusable mirror in protective packaging", 1, false, "/images/dental/front-surface-mouth-mirror.jpeg"),
            new ProductSeed("DE-EXC-414", "spoon-excavator-round-tip", "Round Tip Spoon Excavator", "Dental", "Dental", "Round spoon excavator for controlled caries removal and cavity cleaning. Balanced stainless handle supports accurate tactile control.", "The Round Tip Spoon Excavator is used to remove softened dentin, carious material, and debris from prepared cavities. Its rounded spoon end provides controlled scraping while the grooved handle supports comfort and precision during restorative procedures.", 44m, 58m, 45, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable dental excavator designed for restorative clinical workflows.", "Caries removal;Cavity cleaning;Restorative dentistry;Operative preparation", "Rounded spoon tip;Balanced handle;Controlled scraping action;Reusable stainless steel finish", "Single reusable instrument in protective packaging", 1, false, "/images/dental/spoon-excavator-round-tip.jpeg"),
            new ProductSeed("DE-FORC-415", "straight-serrated-tissue-forceps", "Straight Serrated Tissue Forceps", "Dental", "Dental", "Straight serrated forceps for secure tissue and dressing handling during dental procedures. Textured handle supports comfort and stability.", "The Straight Serrated Tissue Forceps are suitable for dental dressing placement, soft tissue handling, and controlled grasping of small materials. The serrated tip profile improves grip while the straight design fits standard dental and oral surgery trays.", 46m, null, 52, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable dental forceps for operative and surgical dental procedures.", "Tissue handling;Dressing placement;Small item retrieval;Oral surgery support", "Serrated tips;Textured handle;Straight profile;Durable reusable steel", "Single reusable forceps in protective packaging", 1, false, "/images/dental/straight-serrated-tissue-forceps.jpeg"),
            new ProductSeed("DE-BURN-416", "lightweight-dental-ball-burnisher", "Lightweight Dental Ball Burnisher", "Dental", "Dental", "Lightweight ball burnisher for smoothing, shaping, and adapting restorative material. Ergonomic handle supports precise chairside control.", "The Lightweight Dental Ball Burnisher is used for contouring restorations, adapting restorative material, and smoothing margins during operative dentistry. Its rounded working end and lightweight handle provide controlled pressure and tactile accuracy.", 48m, null, 40, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable restorative dental instrument compatible with standard sterilization cycles.", "Restoration contouring;Material adaptation;Margin smoothing;Operative dentistry", "Ball burnisher tip;Lightweight handle;Precise pressure control;Reusable polished finish", "Single reusable instrument in protective packaging", 1, false, "/images/dental/lightweight-dental-ball-burnisher.jpeg")
        };

        var entDefinitions = new[]
        {
            new ProductSeed("ENT-PROB-701", "ball-end-tissue-probe", "Ball End Tissue Probe", "ENT", "ENT", "Smooth ball-end probe for gentle tissue manipulation, debridement support, and fine dissection in ENT procedures. Knurled handle supports steady fingertip control.", "The Ball End Tissue Probe is designed for delicate ENT examination and minor procedural work where atraumatic contact is required. Its rounded tip helps reduce tissue trauma while the slim shaft and textured grip provide precise control in narrow nasal, aural, and throat fields.", 58m, null, 38, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable ENT probe intended for professional clinical and operating room use.", "Tissue manipulation;ENT debridement;Fine dissection;Detail examination", "Smooth ball end;Knurled handle;Slim shaft;Atraumatic contact profile", "Single reusable instrument in protective packaging", 1, false, "/images/ent/ball-end-tissue-probe.png"),
            new ProductSeed("ENT-PLAT-702", "square-cutout-ligature-tie-plate", "Square Cut-Out Ligature Tie Plate", "ENT", "ENT", "Flat stainless steel ligature tie plate with square cut-outs for secure tissue handling and organized ligation support. Smooth edges help reduce tissue irritation.", "The Square Cut-Out Ligature Tie Plate supports secure ligation and tissue organization during ENT surgical workflows. Its repeated square openings allow controlled placement while the polished stainless body provides durability, clean handling, and repeat sterilization compatibility.", 72m, 94m, 26, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable ENT accessory for controlled ligation and tissue management.", "ENT ligation support;Tissue management;Procedure tray organization;Surgical exposure support", "Square cut-outs;Smooth rounded edges;Flat stainless profile;Reusable polished finish", "Single reusable plate in protective packaging", 2, false, "/images/ent/square-cutout-ligature-tie-plate.png"),
            new ProductSeed("ENT-SPEC-703", "ent-nasal-speculum", "ENT Nasal Speculum", "ENT", "ENT", "Spring-action nasal speculum for controlled opening and visualization of the nasal cavity. Balanced grip supports stable examination and procedural access.", "The ENT Nasal Speculum is used to improve visibility and access during nasal examination, packing, cautery support, and minor ENT procedures. Its smooth blades and secure spring action provide stable exposure while maintaining controlled handling.", 126m, 158m, 18, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable nasal speculum for ENT examination and procedural workflows.", "Nasal examination;Anterior rhinoscopy;Packing support;Minor ENT procedures", "Spring-action frame;Smooth blades;Balanced handle;Stable nasal exposure", "Single reusable speculum in protective packaging", 2, true, "/images/ent/ent-nasal-speculum.png"),
            new ProductSeed("ENT-RETR-704", "self-retaining-ent-retractor-frame", "Self-Retaining ENT Retractor Frame", "ENT", "ENT", "Adjustable self-retaining retractor frame for stable hands-free exposure during ENT procedures. Stainless construction supports secure positioning and sterilization.", "The Self-Retaining ENT Retractor Frame is designed to maintain consistent exposure in throat, nasal, and soft tissue procedures where hands-free access improves workflow. Adjustable blades and locking elements allow controlled positioning throughout the procedure.", 286m, null, 7, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable self-retaining ENT retractor for operating room workflows.", "Hands-free exposure;ENT soft tissue retraction;Throat procedures;Surgical access support", "Self-retaining design;Adjustable blade mounts;Stable exposure;Autoclavable stainless steel", "Single reusable retractor frame in reinforced packaging", 5, true, "/images/ent/self-retaining-ent-retractor-frame.png"),
            new ProductSeed("ENT-RETR-705", "self-retaining-throat-retractor", "Self-Retaining Throat Retractor", "ENT", "ENT", "Compact self-retaining throat retractor for stable oral and pharyngeal exposure. Adjustable mechanism supports reliable hands-free efficiency.", "The Self-Retaining Throat Retractor supports controlled retraction during tonsillar, oral cavity, and pharyngeal procedures. Its curved frame and adjustable locking body provide stable exposure while reducing the need for manual assistance.", 238m, 276m, 9, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable ENT retractor designed for throat and oral cavity surgical workflows.", "Throat retraction;Tonsillar exposure;Pharyngeal procedures;Hands-free surgical access", "Curved retractor frame;Secure adjustable lock;Stable hold;Reusable stainless construction", "Single reusable retractor in protective packaging", 4, true, "/images/ent/self-retaining-throat-retractor.png"),
            new ProductSeed("ENT-SUCT-706", "yankauer-suction-tube", "Yankauer Suction Tube", "ENT", "ENT", "Curved Yankauer suction tube for accurate and effective fluid evacuation in ENT and throat procedures. Lightweight control loop supports comfortable handling.", "The Yankauer Suction Tube is used for suctioning blood, fluids, and debris from oral, throat, and ENT surgical fields. Its curved tip improves access and visibility while the stainless steel body supports durability and repeat sterilization.", 84m, null, 30, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable ENT suction instrument for controlled fluid evacuation.", "ENT suction;Throat procedures;Oral cavity fluid removal;Surgical field clearance", "Curved suction tip;Lightweight control loop;Rigid stainless tube;Precise evacuation control", "Single reusable suction tube in protective packaging", 2, false, "/images/ent/yankauer-suction-tube.png"),
            new ProductSeed("ENT-RETR-707", "l-liston-retractor", "L-Liston Retractor", "ENT", "ENT", "Curved L-Liston retractor for enhanced access and controlled tissue retraction in ENT fields. Textured grip improves secure handling.", "The L-Liston Retractor provides controlled retraction for ENT surgical exposure where curved access and stable tissue elevation are required. Its shaped blade and ergonomic handle support visibility and reliable grip during repeated clinical use.", 112m, 138m, 20, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable ENT retractor compatible with standard sterilization cycles.", "ENT exposure;Soft tissue retraction;Throat access;Procedure field visualization", "Curved blade;Textured handle;Stable retraction;Polished reusable finish", "Single reusable retractor in protective packaging", 2, false, "/images/ent/l-liston-retractor.png"),
            new ProductSeed("ENT-FORC-708", "tonsil-holding-forceps", "Tonsil Holding Forceps", "ENT", "ENT", "Angled tonsil holding forceps with oval serrated jaws for firm and safe tissue grip. Ring handles support controlled placement and removal.", "The Tonsil Holding Forceps are designed to grasp and stabilize tonsillar tissue during ENT procedures. Their angled shaft improves access to the oropharyngeal field while oval serrated jaws provide secure grip with controlled tissue handling.", 148m, 178m, 16, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable ENT forceps for tonsillar and throat surgical workflows.", "Tonsil grasping;Oropharyngeal access;Tissue stabilization;ENT surgical handling", "Oval serrated jaws;Angled shaft;Ring handle control;Secure tissue hold", "Single reusable forceps in protective packaging", 3, true, "/images/ent/tonsil-holding-forceps.png"),
            new ProductSeed("ENT-DISS-709", "double-ended-ent-dissector", "Double Ended ENT Dissector", "ENT", "ENT", "Dual-ended ENT dissector with versatile rounded tips for precise tissue separation. Knurled central grip supports superior control.", "The Double Ended ENT Dissector is used for delicate tissue separation, blunt dissection, and controlled exploration in nasal, aural, and throat procedures. Its balanced double-ended design provides two working profiles in one reusable instrument.", 76m, null, 32, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable ENT dissector for precise soft tissue handling.", "Blunt dissection;ENT tissue separation;Fine exploration;Nasal and throat procedures", "Double-ended design;Rounded working tips;Knurled grip;Balanced stainless steel shaft", "Single reusable instrument in protective packaging", 2, false, "/images/ent/double-ended-ent-dissector.png"),
            new ProductSeed("ENT-RONG-710", "ent-kerrison-rongeur", "ENT Kerrison Rongeur", "ENT", "ENT", "Kerrison-style ENT rongeur with sharp punch action for accurate removal of small bone or dense tissue. Serrated handles support controlled cutting force.", "The ENT Kerrison Rongeur is built for precise removal of small bony structures or firm tissue in confined ENT surgical fields. Its spring-assisted punch action and long jaw profile support controlled access during nasal, sinus, and otologic procedures.", 246m, 295m, 10, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable ENT rongeur intended for professional operating room use.", "Sinus access support;Small bone removal;Otologic procedures;ENT surgical trimming", "Kerrison punch action;Long slim jaw;Spring-assisted handle;Controlled cutting force", "Single reusable rongeur in protective packaging", 4, true, "/images/ent/ent-kerrison-rongeur.png"),
            new ProductSeed("ENT-SCIS-711", "micro-ent-scissors", "Micro ENT Scissors", "ENT", "ENT", "Micro scissors with fine tips for accurate tissue handling and delicate cutting in ENT procedures. Ring handles support precise control.", "The Micro ENT Scissors are designed for fine dissection and trimming in delicate ENT surgical fields. Their slim shaft and precision tips support work around narrow nasal, aural, and throat structures while maintaining tactile control.", 158m, null, 18, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable micro scissors for ENT and microsurgical tray use.", "Fine tissue cutting;Micro dissection;Aural procedures;Nasal and throat surgery", "Fine cutting tips;Slim shaft;Ring handle control;Micro precision profile", "Single reusable scissors in protective packaging", 3, true, "/images/ent/micro-ent-scissors.png"),
            new ProductSeed("ENT-FORC-712", "bayonet-ent-tissue-forceps", "Bayonet ENT Tissue Forceps", "ENT", "ENT", "Bayonet tissue forceps with serrated grip for secure handling in deep ENT fields. Offset shaft improves visibility and access.", "The Bayonet ENT Tissue Forceps are used for controlled grasping of tissue, dressing, and small materials in nasal and aural procedures. The bayonet profile keeps the operator's hand out of the line of sight while serrated jaws provide dependable grip.", 92m, 118m, 28, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable ENT tissue forceps for nasal and aural procedures.", "Nasal packing;Aural dressing placement;Deep tissue handling;ENT material retrieval", "Bayonet shaft;Serrated tips;Improved line of sight;Balanced handling", "Single reusable forceps in protective packaging", 2, false, "/images/ent/bayonet-ent-tissue-forceps.png"),
            new ProductSeed("ENT-CLMP-713", "angled-tonsil-clamp-forceps", "Angled Tonsil Clamp Forceps", "ENT", "ENT", "Angled tonsil clamp forceps for secure tissue holding and controlled handling during throat procedures. Curved profile supports access around anatomy.", "The Angled Tonsil Clamp Forceps are designed for grasping and stabilizing tonsillar or throat tissue during ENT procedures. Their angled shaft, ring handles, and serrated working profile support reliable hold with controlled hand positioning.", 168m, 196m, 14, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable ENT clamp forceps for throat and tonsillar workflows.", "Tonsil handling;Throat tissue stabilization;Oropharyngeal procedures;ENT clamping support", "Angled shaft;Secure serrated grip;Ring handles;Controlled throat access", "Single reusable forceps in protective packaging", 3, true, "/images/ent/angled-tonsil-clamp-forceps.png"),
            new ProductSeed("ENT-FORC-714", "tonsil-sponge-holding-forceps", "Tonsil Sponge Holding Forceps", "ENT", "ENT", "Long ring-handle sponge holding forceps with secure lock for firm and safe grip in ENT procedures. Smooth jaws support accurate handling.", "The Tonsil Sponge Holding Forceps are used to hold gauze, sponges, and tissue during tonsillar and throat procedures. The long shaft allows deep access while the locking handle maintains controlled grip throughout clinical use.", 124m, null, 22, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable ENT sponge holding forceps for throat procedure trays.", "Sponge holding;Tonsil procedures;Throat access;ENT dressing placement", "Long shaft;Secure ratchet lock;Smooth jaws;Ring handle control", "Single reusable forceps in protective packaging", 2, false, "/images/ent/tonsil-sponge-holding-forceps.png"),
            new ProductSeed("ENT-ELEV-715", "curved-freer-elevator", "Curved Freer Elevator", "ENT", "ENT", "Curved Freer elevator with finely crafted tip for accurate tissue elevation in ENT procedures. Dual working ends support versatile handling.", "The Curved Freer Elevator supports mucosal elevation, septal work, and controlled tissue separation in nasal and ENT procedures. Its curved fine tip improves access while the textured handle provides stable control for delicate maneuvers.", 86m, 108m, 30, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable ENT elevator designed for nasal and soft tissue procedures.", "Septal elevation;Mucosal separation;Nasal surgery;Fine tissue elevation", "Curved fine tip;Dual-ended profile;Textured grip;Precise tissue elevation", "Single reusable instrument in protective packaging", 2, false, "/images/ent/curved-freer-elevator.png"),
            new ProductSeed("ENT-FORC-716", "micro-alligator-ear-forceps", "Micro Alligator Ear Forceps", "ENT", "ENT", "Micro alligator ear forceps with fine jaw profile for precise grasping in narrow aural spaces. Serrated handle improves comfort and accuracy.", "The Micro Alligator Ear Forceps are designed for removal, placement, and fine manipulation of small materials within the ear canal. Their slim jaw profile and controlled spring action support reliable precision in otologic procedures.", 132m, 164m, 20, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable ENT forceps for otologic and aural procedure workflows.", "Ear canal material retrieval;Otologic procedures;Fine aural grasping;Dressing placement", "Micro alligator jaws;Slim profile;Serrated handle grip;Precise aural control", "Single reusable forceps in protective packaging", 2, true, "/images/ent/micro-alligator-ear-forceps.png")
        };

        var generalSurgeryDefinitions = new[]
        {
            new ProductSeed("GS-MICRO-101", "micro-surgery-instrument-set", "Micro Surgery Instrument Set", "General", "General Surgery", "Comprehensive micro surgery instrument set for fine dissection, gripping, and controlled tissue handling. Built for precision workflows in general surgical theatres.", "The Micro Surgery Instrument Set provides a coordinated selection of stainless steel instruments for delicate general surgery work. It supports fine dissection, tissue handling, retraction, and controlled access where compact instruments and reliable sterilization performance are required.", 289m, null, 8, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery instrument set designed for professional clinical workflows.", "Micro surgery;Fine tissue handling;General surgical dissection;Procedure tray support", "Multi-instrument set;Fine control;Ergonomic handling;Reusable stainless steel construction", "Reusable instrument set in protective tray packaging", 5, true, "/images/general-surgery/micro-surgery-instrument-set.png"),
            new ProductSeed("GS-CALIP-102", "bone-measuring-caliper", "Bone Measuring Caliper", "General", "General Surgery", "Stainless steel measuring caliper for accurate intraoperative sizing and depth assessment. Finger-contoured handle supports stable measurement control.", "The Bone Measuring Caliper is designed for precise measurement of bone dimensions, graft sizing, and surgical planning support. Its marked scale and sliding jaw provide readable, repeatable measurements during general surgical and reconstructive workflows.", 118m, 146m, 24, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery measuring instrument for clinical workflows.", "Bone measurement;Graft sizing;Intraoperative assessment;Reconstructive procedure support", "Readable scale;Sliding jaw;Finger-contoured grip;Reusable stainless finish", "Single reusable instrument in protective packaging", 2, false, "/images/general-surgery/bone-measuring-caliper.png"),
            new ProductSeed("GS-CALIP-103", "curved-bone-measuring-caliper", "Curved Bone Measuring Caliper", "General", "General Surgery", "Curved stainless steel caliper for controlled measurement around irregular anatomy. Serrated grip profile improves handling during surgical assessment.", "The Curved Bone Measuring Caliper supports accurate sizing around curved or difficult-to-access anatomical surfaces. Its bowed measuring arms, scale markings, and textured grip allow dependable measurement during general surgical and reconstructive procedures.", 124m, null, 22, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery measuring instrument for intraoperative use.", "Curved bone measurement;Anatomical sizing;Reconstructive surgery;Surgical planning support", "Curved jaw profile;Precise measuring scale;Serrated grip;Reusable stainless construction", "Single reusable instrument in protective packaging", 2, false, "/images/general-surgery/curved-bone-measuring-caliper.png"),
            new ProductSeed("GS-HEMO-104", "hemostatic-forceps", "Hemostatic Forceps", "General", "General Surgery", "Locking stainless steel hemostatic forceps for secure clamping and controlled tissue handling. Serrated jaws provide reliable grip.", "The Hemostatic Forceps are used to clamp small vessels, control bleeding, and handle tissue during general surgical procedures. Their ratchet lock and serrated jaw profile help maintain stable pressure and accurate placement.", 64m, 82m, 40, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery clamping instrument for professional use.", "Hemostasis;Small vessel clamping;Tissue handling;General procedure trays", "Ratchet lock;Serrated jaws;Ring handle control;Durable stainless steel", "Single reusable forceps in protective packaging", 1, false, "/images/general-surgery/hemostatic-forceps.png"),
            new ProductSeed("GS-CALIP-105", "bone-reduction-caliper-forceps", "Bone Reduction Caliper Forceps", "General", "General Surgery", "Spring-assisted caliper forceps for controlled reduction, spacing, and measurement support. Stainless frame provides stable clinical handling.", "The Bone Reduction Caliper Forceps support controlled positioning and measurement during general surgical and reconstructive procedures. The long curved frame and calibrated contact bar help maintain consistent spacing while the ergonomic handles improve control.", 188m, 228m, 14, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery forceps for measurement and reduction workflows.", "Bone reduction support;Spacing assessment;Reconstructive procedures;Intraoperative measurement", "Spring-assisted action;Caliper-style jaw;Stable frame;Ergonomic handle profile", "Single reusable forceps in protective packaging", 3, true, "/images/general-surgery/bone-reduction-caliper-forceps.png"),
            new ProductSeed("GS-MICRO-106", "micro-surgery-instrument-tray-set", "Micro Surgery Instrument Tray Set", "General", "General Surgery", "General surgery micro instrument tray set for controlled cutting, grasping, and scalpel handling. Designed for organized fine-procedure workflows.", "The Micro Surgery Instrument Tray Set includes essential stainless steel instruments for delicate general surgical tasks. It supports micro dissection, tissue stabilization, precision cutting, and scalpel preparation with a coordinated reusable tray format.", 276m, null, 9, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery instrument set designed for professional clinical workflows.", "Micro dissection;Precision cutting;Tissue grasping;General surgery tray setup", "Coordinated tray set;Multiple instrument profiles;Fine handling;Reusable steel construction", "Reusable instrument set in protective tray packaging", 5, true, "/images/general-surgery/micro-surgery-instrument-tray-set.png"),
            new ProductSeed("GS-SCIS-107", "micro-dissecting-scissors", "Micro Dissecting Scissors", "General", "General Surgery", "Fine micro dissecting scissors for accurate tissue cutting and controlled dissection. Ring handles support steady surgical grip.", "The Micro Dissecting Scissors are designed for fine cutting in delicate general surgery procedures. Their sharp tips, slim blades, and balanced handles provide accurate performance for controlled tissue separation and trimming.", 96m, 124m, 30, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery scissors for precision cutting workflows.", "Fine dissection;Tissue trimming;Micro surgery;General surgical cutting", "Sharp fine tips;Ring handle control;Smooth cutting action;Reusable stainless finish", "Single reusable scissors in protective packaging", 2, false, "/images/general-surgery/micro-dissecting-scissors.png"),
            new ProductSeed("GS-HNDL-108", "micro-surgery-scalpel-handles", "Micro Surgery Scalpel Handles", "General", "General Surgery", "Pair of micro scalpel handles for controlled blade holding and accurate incisions. Ribbed grip supports stable handling.", "The Micro Surgery Scalpel Handles are designed to hold compatible blades securely during fine general surgical work. Their compact profile and ribbed grip support accurate placement, controlled incisions, and repeat sterilization.", 88m, null, 28, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery scalpel handles for precision procedure trays.", "Blade holding;Fine incision control;Micro surgery;General procedure setup", "Pair of handles;Ribbed grip;Secure blade seating;Reusable stainless steel", "Pair of reusable handles in protective packaging", 2, false, "/images/general-surgery/micro-surgery-scalpel-handles.png"),
            new ProductSeed("GS-FORC-109", "micro-dressing-and-dissecting-forceps-set", "Micro Dressing and Dissecting Forceps Set", "General", "General Surgery", "Multi-piece forceps set for delicate dressing, dissection, and tissue handling tasks. Includes straight and angled profiles for precise access.", "The Micro Dressing and Dissecting Forceps Set supports fine grasping, dressing placement, and tissue manipulation during general surgical procedures. Varied tip profiles allow controlled access across different working depths and angles.", 236m, 282m, 10, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery forceps set designed for professional tray workflows.", "Dressing placement;Fine dissection;Tissue handling;Micro surgery support", "Multiple forceps profiles;Straight and angled tips;Fine precision;Reusable stainless construction", "Reusable forceps set in protective tray packaging", 4, true, "/images/general-surgery/micro-dressing-and-dissecting-forceps-set.png"),
            new ProductSeed("GS-SET-110", "scalpel-and-forceps-set", "Scalpel and Forceps Set", "General", "General Surgery", "Two-piece scalpel and forceps set for accurate cutting and secure tissue handling. Stainless steel construction supports routine sterilization.", "The Scalpel and Forceps Set combines a reusable scalpel handle with precision forceps for general surgical preparation, incision support, and small tissue handling. It is suited for operating room trays and outpatient procedural setups.", 118m, null, 24, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery instrument set for cutting and grasping workflows.", "Incision support;Tissue grasping;Procedure setup;General surgery trays", "Scalpel handle included;Precision forceps;Secure grip;Reusable stainless steel", "Two-piece reusable set in protective packaging", 2, false, "/images/general-surgery/scalpel-and-forceps-set.png"),
            new ProductSeed("GS-ELEV-111", "lister-bone-elevator", "Lister Bone Elevator", "General", "General Surgery", "Lister bone elevator for controlled tissue elevation and bone surface access. Ring handle profile supports reliable leverage.", "The Lister Bone Elevator is used to elevate tissue, assist exposure, and support controlled manipulation around bone surfaces during general surgical procedures. Its smooth working end and long handle provide dependable access in deeper fields.", 94m, 116m, 26, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery elevator for clinical procedure trays.", "Tissue elevation;Bone surface exposure;General surgical access;Reconstructive support", "Smooth elevator blade;Ring handle profile;Long shaft;Reusable stainless finish", "Single reusable instrument in protective packaging", 2, false, "/images/general-surgery/lister-bone-elevator.png"),
            new ProductSeed("GS-FORC-112", "jeweller-forceps-set", "Jeweller Forceps Set", "General", "General Surgery", "Fine-tip jeweller forceps set for delicate handling of small tissue and materials. Multiple angled profiles support precision access.", "The Jeweller Forceps Set is designed for delicate tissue handling, fine material placement, and microsurgical support in general surgery. The assorted profiles allow controlled grasping in confined working areas.", 172m, null, 18, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery forceps set for delicate handling workflows.", "Fine tissue handling;Material placement;Micro surgery support;General surgical precision work", "Fine precision tips;Multiple angles;Comfort grip;Reusable stainless steel set", "Reusable forceps set in protective packaging", 3, true, "/images/general-surgery/jeweller-forceps-set.png"),
            new ProductSeed("GS-RETR-113", "skin-hook-retractor", "Skin Hook Retractor", "General", "General Surgery", "Two-prong skin hook retractor for precise skin edge control and exposure. Knurled handle provides stable grip.", "The Skin Hook Retractor is used to retract skin edges and superficial tissue during general surgical procedures. Its fine hook tips and textured handle allow controlled exposure with minimal tissue disruption.", 62m, 78m, 34, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery retractor for professional clinical workflows.", "Skin edge retraction;Superficial exposure;Minor surgery;General procedure support", "Two-prong hook tip;Knurled handle;Precise control;Reusable stainless steel", "Single reusable retractor in protective packaging", 1, false, "/images/general-surgery/skin-hook-retractor.png"),
            new ProductSeed("GS-RETR-114", "senn-miller-skin-retractor", "Senn-Miller Skin Retractor", "General", "General Surgery", "Double-ended Senn-Miller skin retractor for controlled superficial tissue exposure. Curved prongs and smooth blade support versatile use.", "The Senn-Miller Skin Retractor is designed for skin and soft tissue retraction in general surgical procedures. Its dual working ends provide flexible exposure options for minor surgery, wound work, and superficial dissection.", 84m, null, 30, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery retractor for skin and soft tissue workflows.", "Skin retraction;Soft tissue exposure;Minor surgery;Wound procedure support", "Double-ended design;Curved prongs;Smooth blade end;Reusable stainless finish", "Single reusable retractor in protective packaging", 2, false, "/images/general-surgery/senn-miller-skin-retractor.png"),
            new ProductSeed("GS-SCIS-115", "iris-scissors-ring-handle-set", "Iris Scissors Ring Handle Set", "General", "General Surgery", "Ring-handle iris scissors set for fine precision cutting and clean tissue trimming. Multiple curved profiles support versatile use.", "The Iris Scissors Ring Handle Set is designed for fine dissection, delicate trimming, and accurate cutting in general surgery. The assorted scissors provide controlled blade action and smooth performance across different access angles.", 198m, 236m, 12, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery scissors set for fine cutting workflows.", "Fine dissection;Delicate trimming;General surgery cutting;Procedure tray setup", "Multiple iris scissors;Sharp fine tips;Ring handle control;Smooth cutting action", "Reusable scissors set in protective packaging", 3, true, "/images/general-surgery/iris-scissors-ring-handle-set.png"),
            new ProductSeed("GS-SCIS-116", "iris-spring-scissors-set", "Iris Spring Scissors Set", "General", "General Surgery", "Spring-handle iris scissors set for precise cutting with reduced hand fatigue. Curved and fine blade profiles support controlled trimming.", "The Iris Spring Scissors Set provides smooth spring-assisted cutting for fine general surgical work. The lightweight handles and sharp blades support delicate tissue trimming, micro dissection, and repetitive precision cutting.", 212m, null, 11, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable general surgery spring scissors set for precision cutting workflows.", "Micro dissection;Fine cutting;Delicate tissue trimming;General surgical precision work", "Spring-handle design;Sharp fine blades;Reduced hand fatigue;Reusable stainless construction", "Reusable scissors set in protective packaging", 3, true, "/images/general-surgery/iris-spring-scissors-set.png")
        };

        var veterinaryInstrumentDefinitions = new[]
        {
            new ProductSeed("VT-KERR-101", "veterinary-straight-kerrison-rongeur-plate", "Veterinary Straight Kerrison Rongeur Plate", "Veterinary", "Veterinary Orthopedic", "Straight stainless steel rongeur plate for controlled bone trimming and removal. Designed for veterinary orthopedic access where accuracy and durability are required.", "The Veterinary Straight Kerrison Rongeur Plate supports precise removal of small bone sections during animal orthopedic procedures. Its polished stainless steel profile provides reliable strength, smooth handling, and repeat sterilization compatibility for veterinary surgical trays.", 126m, 158m, 18, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable veterinary orthopedic instrument for professional clinical workflows.", "Small bone removal;Veterinary orthopedic access;Fracture repair support;Companion-animal surgery", "Straight rongeur plate profile;Polished steel finish;Controlled bone removal;Reusable surgical grade construction", "Single reusable instrument in protective packaging", 3, false, "/images/veterinary/veterinary-straight-kerrison-rongeur-plate.jpeg"),
            new ProductSeed("VT-TRAY-102", "veterinary-stainless-instrument-tray-with-lid", "Veterinary Stainless Instrument Tray With Lid", "Veterinary", "Veterinary Orthopedic", "Covered stainless steel tray for organizing and protecting veterinary surgical instruments. Built for clean storage, transport, and sterile workflow preparation.", "The Veterinary Stainless Instrument Tray With Lid is designed for clinical instrument handling in veterinary operating rooms. Its rigid stainless steel construction, fitted lid, and smooth internal surfaces support organized storage, cleaning, and sterilization workflows.", 92m, null, 24, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable veterinary instrument tray for operating room workflows.", "Instrument organization;Sterile preparation;Veterinary procedure trays;Storage and transport", "Covered tray design;Smooth internal surface;Rigid steel body;Reusable clinical storage", "Single tray with fitted lid in protective packaging", 2, false, "/images/veterinary/veterinary-stainless-instrument-tray-with-lid.jpeg"),
            new ProductSeed("VT-PLATE-103", "veterinary-y-shaped-locking-bone-plate", "Veterinary Y-Shaped Locking Bone Plate", "Veterinary", "Veterinary Orthopedic", "Y-shaped locking bone plate for veterinary fracture fixation and reconstructive support. Multiple screw holes allow stable positioning across branching anatomy.", "The Veterinary Y-Shaped Locking Bone Plate is engineered for companion-animal orthopedic repair where controlled alignment and stable fixation are required. Its contoured stainless steel body supports anatomical placement, reliable screw seating, and repeatable surgical handling.", 184m, 224m, 16, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable veterinary fixation plate for orthopedic surgical use.", "Fracture fixation;Companion-animal orthopedic repair;Bone stabilization;Reconstructive veterinary surgery", "Y-shaped profile;Multiple locking holes;Smooth contoured edges;Stable fixation support", "Single plate in protective sterile-ready packaging", 3, false, "/images/veterinary/veterinary-y-shaped-locking-bone-plate.jpeg"),
            new ProductSeed("VT-PIN-104", "veterinary-cannulated-fixation-pin", "Veterinary Cannulated Fixation Pin", "Veterinary", "Veterinary Orthopedic", "Cannulated stainless steel fixation pin for guided orthopedic placement. Precision holes and a polished shaft support controlled alignment in veterinary repair.", "The Veterinary Cannulated Fixation Pin is intended for guided support during small-animal fracture management and orthopedic reconstruction. Its stainless steel construction provides dependable rigidity while the cannulated design assists accurate positioning in clinical workflows.", 74m, 96m, 30, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable veterinary fixation pin for orthopedic procedures.", "Guided fixation;Fracture alignment;Veterinary orthopedic repair;Small-animal surgery", "Cannulated shaft;Polished steel finish;Controlled guide placement;Reusable fixation support", "Single reusable pin in protective packaging", 2, false, "/images/veterinary/veterinary-cannulated-fixation-pin.jpeg"),
            new ProductSeed("VT-OSTE-105", "veterinary-osteotome-with-fiber-handle", "Veterinary Osteotome With Fiber Handle", "Veterinary", "Veterinary Orthopedic", "Flat-tip veterinary osteotome with a durable fiber handle for controlled bone shaping. Designed for steady grip and clean force transfer during orthopedic work.", "The Veterinary Osteotome With Fiber Handle supports precise bone cutting, shaping, and preparation in animal orthopedic procedures. Its stainless working end and ergonomic fiber handle provide balanced control, reliable leverage, and practical sterilization compatibility.", 118m, null, 22, "Premium surgical stainless steel with fiber handle", "Steam sterilization compatible", "Reusable veterinary osteotome for professional orthopedic use.", "Bone shaping;Osteotomy support;Veterinary fracture repair;Orthopedic preparation", "Flat cutting tip;Durable fiber handle;Balanced force transfer;Controlled surgical handling", "Single reusable osteotome in protective packaging", 3, false, "/images/veterinary/veterinary-osteotome-with-fiber-handle.jpeg"),
            new ProductSeed("VT-RETR-106", "veterinary-curved-bone-retractor", "Veterinary Curved Bone Retractor", "Veterinary", "Veterinary Orthopedic", "Curved stainless steel bone retractor for controlled exposure during veterinary orthopedic procedures. The angled working end supports stable access around bone and soft tissue.", "The Veterinary Curved Bone Retractor is built for retracting soft tissue and improving visibility during animal fracture repair and reconstructive surgery. Its contoured stainless steel body provides firm leverage, durable performance, and repeat sterilization compatibility.", 136m, 168m, 18, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable veterinary retractor for orthopedic surgical trays.", "Bone exposure;Soft tissue retraction;Fracture repair support;Veterinary reconstruction", "Curved working profile;Stable retraction control;Smooth polished finish;Reusable steel construction", "Single reusable retractor in protective packaging", 3, false, "/images/veterinary/veterinary-curved-bone-retractor.jpeg"),
            new ProductSeed("VT-PLATE-107", "veterinary-straight-locking-plate-set", "Veterinary Straight Locking Plate Set", "Veterinary", "Veterinary Orthopedic", "Assorted straight locking plates for veterinary fracture fixation. Multiple lengths support flexible selection across companion-animal orthopedic cases.", "The Veterinary Straight Locking Plate Set provides a coordinated selection of stainless steel plates for small-animal bone stabilization. Each plate is shaped for reliable screw seating, clean contouring, and dependable support during orthopedic repair workflows.", 248m, 292m, 10, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable veterinary locking plates for orthopedic fixation workflows.", "Fracture fixation;Bone stabilization;Companion-animal repair;Veterinary orthopedic plating", "Multiple plate lengths;Locking screw holes;Smooth contoured edges;Reusable fixation set", "Plate set in protective clinical packaging", 4, false, "/images/veterinary/veterinary-straight-locking-plate-set.jpeg"),
            new ProductSeed("VT-DRILL-108", "veterinary-orthopedic-screwdriver-bit-set", "Veterinary Orthopedic Screwdriver Bit Set", "Veterinary", "Veterinary Orthopedic", "Orthopedic screwdriver handle and interchangeable bits for veterinary fixation work. Built for controlled screw placement and practical instrument tray setup.", "The Veterinary Orthopedic Screwdriver Bit Set supports implant preparation, screw insertion, and hardware adjustment in animal orthopedic procedures. The reusable handle and precision bit profiles provide steady engagement, clean handling, and organized clinical use.", 198m, null, 14, "Premium surgical stainless steel with ergonomic polymer handle", "Steam sterilization compatible for metal components", "Reusable veterinary driver set for orthopedic fixation workflows.", "Screw insertion;Implant adjustment;Veterinary fixation;Orthopedic tray setup", "Interchangeable bit set;Ergonomic handle;Precision screw engagement;Reusable clinical format", "Driver handle with assorted bits in protective packaging", 4, false, "/images/veterinary/veterinary-orthopedic-screwdriver-bit-set.jpeg"),
            new ProductSeed("VT-PLATE-109", "veterinary-t-shaped-locking-bone-plate", "Veterinary T-Shaped Locking Bone Plate", "Veterinary", "Veterinary Orthopedic", "T-shaped locking bone plate for stable veterinary orthopedic fixation. The broad head and straight shaft support controlled placement around fracture sites.", "The Veterinary T-Shaped Locking Bone Plate is designed for small-animal orthopedic repair where stable fixation and precise screw positioning are needed. Its polished stainless steel profile supports reliable alignment, strong construct support, and repeatable surgical handling.", 172m, 214m, 18, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable veterinary fixation plate for orthopedic surgical use.", "Fracture stabilization;Veterinary bone repair;Companion-animal fixation;Reconstructive surgery", "T-shaped plate profile;Multiple locking holes;Smooth rounded edges;Stable orthopedic support", "Single plate in protective sterile-ready packaging", 3, false, "/images/veterinary/veterinary-t-shaped-locking-bone-plate.jpeg"),
            new ProductSeed("VT-SCIS-110", "veterinary-curved-dissecting-scissors-gold-handle", "Veterinary Curved Dissecting Scissors Gold Handle", "Veterinary", "Veterinary Orthopedic", "Curved veterinary dissecting scissors with gold ring handles for precise tissue cutting. Fine curved blades support controlled access in delicate surgical fields.", "The Veterinary Curved Dissecting Scissors Gold Handle instrument is designed for accurate dissection and tissue trimming during animal surgical procedures. Its curved stainless steel blades, balanced ring handles, and polished finish support clean cutting and dependable clinical handling.", 84m, 106m, 30, "Premium surgical stainless steel with gold-finish handles", "Steam sterilization compatible", "Reusable veterinary scissors for professional clinical workflows.", "Soft tissue dissection;Veterinary surgical trimming;Orthopedic exposure support;Fine cutting", "Curved fine blades;Gold ring handles;Smooth cutting action;Reusable surgical steel", "Single reusable scissors in protective packaging", 2, false, "/images/veterinary/veterinary-curved-dissecting-scissors-gold-handle.jpeg"),
            new ProductSeed("VT-SCIS-111", "veterinary-operating-scissors-straight", "Veterinary Operating Scissors Straight", "Veterinary", "Veterinary Orthopedic", "Straight operating scissors for reliable tissue cutting in veterinary procedures. Balanced ring handles and sharp blades support consistent clinical performance.", "The Veterinary Operating Scissors Straight instrument supports routine cutting, trimming, and dissection in animal surgical workflows. Its stainless steel build, smooth blade action, and reusable construction make it suitable for orthopedic exposure and general veterinary tray use.", 68m, null, 36, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable veterinary operating scissors for clinical use.", "Tissue cutting;Veterinary dissection;Procedure tray support;Orthopedic exposure", "Straight blade profile;Balanced ring handles;Sharp cutting edges;Reusable steel finish", "Single reusable scissors in protective packaging", 2, false, "/images/veterinary/veterinary-operating-scissors-straight.jpeg"),
            new ProductSeed("VT-SCIS-112", "veterinary-curved-precision-scissors", "Veterinary Curved Precision Scissors", "Veterinary", "Veterinary Orthopedic", "Curved precision scissors for controlled veterinary tissue trimming. The fine blade profile supports clean access in compact surgical spaces.", "The Veterinary Curved Precision Scissors instrument is designed for delicate cutting and trimming during animal surgical procedures. Its curved stainless steel blades improve visibility and reach while the ring handles provide stable control for repeatable clinical use.", 78m, 98m, 32, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable veterinary precision scissors for professional workflows.", "Fine tissue trimming;Curved dissection;Veterinary surgical access;Orthopedic exposure support", "Curved fine blades;Compact precision profile;Stable ring handles;Reusable stainless finish", "Single reusable scissors in protective packaging", 2, false, "/images/veterinary/veterinary-curved-precision-scissors.jpeg"),
            new ProductSeed("VT-RETR-113", "veterinary-curved-soft-tissue-retractor", "Veterinary Curved Soft Tissue Retractor", "Veterinary", "Veterinary Orthopedic", "Curved soft tissue retractor for delicate veterinary exposure and access. Slim stainless steel arms support controlled positioning around small operative fields.", "The Veterinary Curved Soft Tissue Retractor is built for improving access during animal orthopedic and soft tissue procedures. Its curved working end, lightweight stainless construction, and smooth finish help maintain visibility while reducing unnecessary tissue stress.", 124m, null, 20, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable veterinary retractor for orthopedic and soft tissue workflows.", "Soft tissue retraction;Veterinary orthopedic exposure;Small field access;Companion-animal surgery", "Curved slim working end;Controlled retraction;Smooth polished surface;Reusable steel construction", "Single reusable retractor in protective packaging", 3, false, "/images/veterinary/veterinary-curved-soft-tissue-retractor.jpeg"),
            new ProductSeed("VT-PLATE-114", "veterinary-curved-reconstruction-bone-plate", "Veterinary Curved Reconstruction Bone Plate", "Veterinary", "Veterinary Orthopedic", "Curved reconstruction bone plate for veterinary orthopedic stabilization. The arched profile supports contouring around curved anatomy and fracture sites.", "The Veterinary Curved Reconstruction Bone Plate is designed for animal fracture repair where anatomical contouring and stable screw placement are required. Its polished stainless steel body, rounded edges, and multiple plate holes support reliable fixation in veterinary orthopedic workflows.", 162m, 198m, 20, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable veterinary reconstruction plate for orthopedic fixation.", "Curved bone stabilization;Fracture repair;Veterinary reconstruction;Companion-animal orthopedic plating", "Curved anatomical profile;Multiple fixation holes;Smooth rounded edges;Reusable plate construction", "Single reconstruction plate in protective packaging", 3, false, "/images/veterinary/veterinary-curved-reconstruction-bone-plate.jpeg"),
            new ProductSeed("VT-SCIS-115", "veterinary-fine-point-operating-scissors", "Veterinary Fine Point Operating Scissors", "Veterinary", "Veterinary Orthopedic", "Fine point operating scissors for precise veterinary cutting and tissue trimming. Slim blades and ring handles support controlled work in small operative fields.", "The Veterinary Fine Point Operating Scissors instrument is intended for accurate trimming, dissection, and access support in animal surgical workflows. Its fine stainless steel blade profile offers clean cutting control while the reusable design fits standard veterinary sterilization practices.", 72m, 92m, 34, "Premium surgical stainless steel", "Steam sterilization compatible", "Reusable veterinary fine scissors for clinical procedure trays.", "Fine cutting;Veterinary tissue trimming;Small-field dissection;Orthopedic exposure support", "Fine pointed blades;Balanced ring handles;Clean cutting control;Reusable stainless construction", "Single reusable scissors in protective packaging", 2, false, "/images/veterinary/veterinary-fine-point-operating-scissors.jpeg")
        };

        var seedDefinitions = definitions
            .Concat(orthopedicDefinitions)
            .Concat(dentalDefinitions)
            .Concat(entDefinitions)
            .Concat(generalSurgeryDefinitions)
            .Concat(veterinaryInstrumentDefinitions)
            .ToArray();

        var existingProducts = await dbContext.Products.ToListAsync(cancellationToken);
        var productsBySku = existingProducts
            .Where(product => !string.IsNullOrWhiteSpace(product.Sku))
            .GroupBy(product => product.Sku, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var productsBySlug = existingProducts
            .Where(product => !string.IsNullOrWhiteSpace(product.Slug))
            .GroupBy(product => product.Slug, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var processedSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var processedSlugs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var definition in seedDefinitions)
        {
            if (!processedSkus.Add(definition.Sku) || !processedSlugs.Add(definition.Slug))
            {
                continue;
            }

            productsBySku.TryGetValue(definition.Sku, out var skuProduct);
            productsBySlug.TryGetValue(definition.Slug, out var slugProduct);

            var product = skuProduct ?? slugProduct;
            if (product is null)
            {
                product = new Product();
                dbContext.Products.Add(product);
            }

            var canUseSku = skuProduct is null || ReferenceEquals(skuProduct, product);
            var canUseSlug = slugProduct is null || ReferenceEquals(slugProduct, product);

            ApplyProductDefinition(product, definition, categories[definition.CategoryRouteKey], canUseSku, canUseSlug);

            if (canUseSku)
            {
                productsBySku[definition.Sku] = product;
            }

            if (canUseSlug)
            {
                productsBySlug[definition.Slug] = product;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return await dbContext.Products
            .Include(product => product.Category)
            .ToDictionaryAsync(product => product.Sku, cancellationToken);
    }

    private static void ApplyProductDefinition(
        Product product,
        ProductSeed definition,
        Category category,
        bool canUseSku,
        bool canUseSlug)
    {
        product.CategoryId = category.Id;
        if (canUseSku)
        {
            product.Sku = definition.Sku;
        }

        if (canUseSlug)
        {
            product.Slug = definition.Slug;
        }

        product.Name = definition.Name;
        product.Badge = definition.Badge;
        product.ShortDescription = definition.ShortDescription;
        product.LongDescription = definition.LongDescription;
        product.Price = definition.Price;
        product.CompareAtPrice = definition.CompareAtPrice;
        product.StockQuantity = definition.StockQuantity;
        product.Material = definition.Material;
        product.SterilizationMethod = definition.SterilizationMethod;
        product.ComplianceNotes = definition.ComplianceNotes;
        product.ClinicalApplication = definition.ClinicalApplication;
        product.Highlights = definition.Highlights;
        product.Packaging = definition.Packaging;
        product.LeadTimeDays = definition.LeadTimeDays;
        product.Featured = definition.Featured;
        product.Brand = "MHK Surginova";
        product.ImageUrl = definition.ImageUrl;
    }

    private static async Task<AdminProfile> EnsureAdminProfileAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var profile = await dbContext.AdminProfiles.SingleOrDefaultAsync(existingProfile => existingProfile.Email == "mhksurginova@gmail.com", cancellationToken);
        if (profile is not null)
        {
            return profile;
        }

        profile = new AdminProfile
        {
            FullName = "Dr. Aris Thorne",
            Title = "Chief Procurement Lead",
            Email = "mhksurginova@gmail.com",
            Phone = "+1 (323) 555-0184",
            Location = "Los Angeles, CA",
            Bio = "Leading clinical procurement operations across sterile inventory, analytics, and hospital logistics.",
            PreferredRegion = "North America"
        };

        dbContext.AdminProfiles.Add(profile);
        await dbContext.SaveChangesAsync(cancellationToken);

        return profile;
    }

    private static async Task<PaymentSettings> EnsurePaymentSettingsAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var paymentSettings = await dbContext.PaymentSettings.OrderBy(setting => setting.Id).FirstOrDefaultAsync(cancellationToken);
        if (paymentSettings is not null)
        {
            return paymentSettings;
        }

        paymentSettings = new PaymentSettings
        {
            PaymentInstructionTitle = "Manual Bank Transfer",
            PaymentInstructionText = "Complete your order by transferring the payable amount to the account below. Use your order reference in the transfer note so our finance team can verify the payment without delay.",
            AccountTitle = "MHK Surginova",
            AccountNumber = "01234567890123",
            BankName = "National Surgical Commerce Bank",
            TransferNote = "Please write your order number in the transfer reference and email the payment slip to the support address below.",
            OrderConfirmationNote = "Your order has been created successfully. It will move into procurement review as soon as payment proof is confirmed by the MHK Surginova team.",
            SupportEmail = "mhksurginova@gmail.com",
            SupportPhone = "+92 300 0000000",
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.PaymentSettings.Add(paymentSettings);
        await dbContext.SaveChangesAsync(cancellationToken);

        return paymentSettings;
    }

    private static async Task EnsureProductImagesAsync(
        AppDbContext dbContext,
        IReadOnlyDictionary<string, Product> products,
        CancellationToken cancellationToken)
    {
        var existingImageKeys = (await dbContext.ProductImages
                .Select(image => new { image.ProductId, image.ImageUrl })
                .ToListAsync(cancellationToken))
            .Select(image => $"{image.ProductId}|{image.ImageUrl}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var product in products.Values)
        {
            if (existingImageKeys.Add($"{product.Id}|{product.ImageUrl}"))
            {
                dbContext.ProductImages.Add(new ProductImage
                {
                    ProductId = product.Id,
                    ImageUrl = product.ImageUrl,
                    AltText = product.Name,
                    DisplayOrder = 1,
                    IsPrimary = true
                });
            }

            if (existingImageKeys.Add($"{product.Id}|{product.Category.ImageUrl}"))
            {
                dbContext.ProductImages.Add(new ProductImage
                {
                    ProductId = product.Id,
                    ImageUrl = product.Category.ImageUrl,
                    AltText = $"{product.Name} alternate view",
                    DisplayOrder = 2,
                    IsPrimary = false
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task EnsureOrdersAsync(
        AppDbContext dbContext,
        IReadOnlyDictionary<string, Product> products,
        AdminProfile profile,
        PaymentSettings paymentSettings,
        CancellationToken cancellationToken)
    {
        var existingOrder = await dbContext.Orders
            .Include(order => order.Items)
            .Include(order => order.TimelineEvents)
            .Include(order => order.ReturnRequests)
            .SingleOrDefaultAsync(order => order.OrderNumber == "MHK-240915", cancellationToken);

        if (existingOrder is not null)
        {
            return;
        }

        var titaniumPlate = products["OR-PLATE-001"];
        var extractionForceps = products["DE-FRC-151"];
        var surgiShield = products["GS-SHIELD-805"];

        var order = new Order
        {
            OrderNumber = "MHK-240915",
            TrackingNumber = "TRK-884201",
            CustomerName = "Dr. Sarah Khan",
            CustomerEmail = "sarah.khan@nssurgical.org",
            Organization = "North Shore Surgical Center",
            Department = "Orthopedic Theatre",
            Phone = "+1 (213) 555-0148",
            AddressLine1 = "700 Clinical Way",
            City = "Los Angeles",
            Region = "CA",
            PostalCode = "90001",
            Country = "United States",
            PaymentMethod = "Corporate Billing",
            Status = "In Transit",
            ShipmentStatus = "Priority sterile dispatch",
            Subtotal = (2 * titaniumPlate.Price) + (5 * extractionForceps.Price) + surgiShield.Price,
            ShippingCost = 145m,
            TaxAmount = 215.30m,
            DiscountAmount = 120m,
            Total = ((2 * titaniumPlate.Price) + (5 * extractionForceps.Price) + surgiShield.Price) + 145m + 215.30m - 120m,
            PlacedAtUtc = DateTimeOffset.UtcNow.AddDays(-2),
            EstimatedDeliveryUtc = DateTimeOffset.UtcNow.AddDays(3),
            ProcurementNotes = $"Handled by {profile.FullName}",
            OrderNotes = "Deliver through the orthopedic receiving desk during daytime operations.",
            PaymentInstructionSnapshot = $"{paymentSettings.PaymentInstructionTitle}: {paymentSettings.BankName} / {paymentSettings.AccountNumber}"
        };

        order.Items.Add(new OrderItem
        {
            ProductId = titaniumPlate.Id,
            ProductName = titaniumPlate.Name,
            ProductSku = titaniumPlate.Sku,
            Quantity = 2,
            UnitPrice = titaniumPlate.Price
        });

        order.Items.Add(new OrderItem
        {
            ProductId = extractionForceps.Id,
            ProductName = extractionForceps.Name,
            ProductSku = extractionForceps.Sku,
            Quantity = 5,
            UnitPrice = extractionForceps.Price
        });

        order.Items.Add(new OrderItem
        {
            ProductId = surgiShield.Id,
            ProductName = surgiShield.Name,
            ProductSku = surgiShield.Sku,
            Quantity = 1,
            UnitPrice = surgiShield.Price
        });

        order.TimelineEvents.Add(new OrderTimelineEvent
        {
            Status = "Ordered",
            Title = "Procurement approved",
            Description = "Institutional purchase order approved and released to sterile fulfillment.",
            EventUtc = DateTimeOffset.UtcNow.AddDays(-2)
        });

        order.TimelineEvents.Add(new OrderTimelineEvent
        {
            Status = "Packed",
            Title = "Clinical packing completed",
            Description = "Items packed in monitored sterile containers with QA documentation attached.",
            EventUtc = DateTimeOffset.UtcNow.AddDays(-1)
        });

        order.TimelineEvents.Add(new OrderTimelineEvent
        {
            Status = "Transit",
            Title = "Global logistics dispatch",
            Description = "Order transferred to medical courier with temperature-controlled routing.",
            EventUtc = DateTimeOffset.UtcNow.AddHours(-14)
        });

        order.ReturnRequests.Add(new ReturnRequest
        {
            Reason = "Packaging seal inspection requested on one accessory item.",
            Status = "Reviewing",
            RequestedAtUtc = DateTimeOffset.UtcNow.AddHours(-6),
            ResolutionNotes = "QA review in progress, replacement held at local hub."
        });

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private sealed record ProductSeed(
        string Sku,
        string Slug,
        string Name,
        string CategoryRouteKey,
        string Badge,
        string ShortDescription,
        string LongDescription,
        decimal Price,
        decimal? CompareAtPrice,
        int StockQuantity,
        string Material,
        string SterilizationMethod,
        string ComplianceNotes,
        string ClinicalApplication,
        string Highlights,
        string Packaging,
        int LeadTimeDays,
        bool Featured,
        string ImageUrl);
}
