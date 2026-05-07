using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.Domain;

namespace MhkSurginova.Tests;

public sealed class SiteFlowTests
{
    private static readonly string[] HiddenProductSkus =
    [
        "OR-PLATE-001",
        "DE-FRC-151",
        "ENT-FRC-410",
        "GS-SHIELD-805",
        "VT-PLATE-880"
    ];

    private static readonly string[] HiddenProductSlugs =
    [
        "titanium-multi-angle-locking-plate",
        "extraction-forceps-151",
        "auris-micro-forceps-set",
        "surgishield-xl",
        "vet-plate-lcp-system"
    ];

    [Fact]
    public async Task PublicHome_UsesCleanHeader_AndConnectedCategoryLinks()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/");

        Assert.Contains(">Home<", html);
        Assert.Contains(">Categories<", html);
        Assert.Contains(">Products<", html);
        Assert.Contains(">Contact<", html);
        Assert.DoesNotContain(">Admin<", html);
        Assert.DoesNotContain(">Analytics<", html);
        Assert.DoesNotContain("/admin", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("data-search-open", html);
        Assert.Contains("data-search-modal hidden", html);
        Assert.Contains("/Categories/Orthopedic", html);
        Assert.Contains("/Categories/Dental", html);
        Assert.Contains("/Categories/ENT", html);
        Assert.Contains("/Categories/General", html);
        Assert.Contains("/Categories/Veterinary", html);
        Assert.DoesNotContain("{{DATA:SCREEN", html);
        Assert.DoesNotContain("href=\"#\"", html);
    }

    [Fact]
    public async Task PublicHome_RendersThemeToggle_AndFaqChatbotChrome()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/");

        Assert.Contains("data-theme-toggle", html);
        Assert.Contains("data-faq-chatbot", html);
        Assert.Contains("Please select your preferred language", html);
        Assert.Contains("/faq/chatbot/questions", html);
    }

    [Fact]
    public async Task FaqEndpoint_ReturnsLocalizedQuestionSet()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/faq/chatbot/questions?language=roman-urdu");
        var json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"languageKey\":\"roman-urdu\"", json);
        Assert.Contains("Aap kaun si products offer karte hain?", json);
        Assert.Contains("Hum surgical instruments", json);
    }

    [Fact]
    public async Task AdminRoutes_RedirectAnonymousUsers_ToUnifiedLogin()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/admin");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/Login", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task PageMap_ListsConnectedPublic_AndAdminRoutes()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient();

        await LoginAsync(client, "/Account/Login", IdentitySeedData.AdminEmail, IdentitySeedData.AdminPassword);

        var html = await client.GetStringAsync("/system/page-map");

        Assert.Contains("/Checkout", html);
        Assert.Contains("/admin/products", html);
        Assert.Contains("/admin/notifications", html);
        Assert.Contains("/system/validation", html);
    }

    [Fact]
    public async Task SystemRoutes_RedirectAnonymousUsers_ToUnifiedLogin()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var pageMapResponse = await client.GetAsync("/system/page-map");
        var validationResponse = await client.GetAsync("/system/validation");

        Assert.Equal(HttpStatusCode.Redirect, pageMapResponse.StatusCode);
        Assert.StartsWith("/Account/Login", pageMapResponse.Headers.Location?.ToString());
        Assert.Equal(HttpStatusCode.Redirect, validationResponse.StatusCode);
        Assert.StartsWith("/Account/Login", validationResponse.Headers.Location?.ToString());
    }

    [Fact]
    public async Task ProductDetail_AndLegacyRoutes_Work()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var product = await factory.GetProductAsync();

        var detailResponse = await client.GetAsync($"/Products/{product.Slug}");
        var detailHtml = await detailResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        Assert.Contains(product.Name, detailHtml);
        Assert.Contains("Click to WhatsApp", detailHtml);
        Assert.Contains("https://wa.me/923000000000", detailHtml);
        Assert.Contains("Add to Cart", detailHtml);
        Assert.Contains("Buy Now", detailHtml);

        var legacyDetailResponse = await client.GetAsync($"/Product/Details/{product.Id}");
        var legacyDetailHtml = await legacyDetailResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, legacyDetailResponse.StatusCode);
        Assert.Contains(product.Name, legacyDetailHtml);

        var legacyCategoryResponse = await client.GetAsync("/Product/Orthopedic");
        Assert.Equal(HttpStatusCode.Redirect, legacyCategoryResponse.StatusCode);
        Assert.EndsWith("/Categories/Orthopedic", legacyCategoryResponse.Headers.Location?.ToString());
    }

    [Fact]
    public async Task ProductCards_DetailsOpenPurchasePage_AndAddButtonsSendCustomersToCart()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var visibleOrthopedicProduct = await dbContext.Products
            .Include(product => product.Category)
            .Where(product => product.Category.RouteKey == "Orthopedic")
            .Where(product => product.Featured)
            .Where(product => !HiddenProductSkus.Contains(product.Sku))
            .OrderBy(product => product.Id)
            .FirstAsync();
        var visibleProductPath = $"/Products/{visibleOrthopedicProduct.Slug}";

        var productsHtml = await client.GetStringAsync("/Products");
        var categoryHtml = await client.GetStringAsync("/Categories/Orthopedic");
        var homeHtml = await client.GetStringAsync("/");

        Assert.Contains("product-card-link", productsHtml);
        Assert.Contains(visibleProductPath, productsHtml);
        Assert.Contains("name=\"returnUrl\" value=\"/Cart\"", productsHtml);
        Assert.Contains("product-card-link", categoryHtml);
        Assert.Contains(visibleProductPath, categoryHtml);
        Assert.Contains("name=\"returnUrl\" value=\"/Cart\"", categoryHtml);
        Assert.Contains("product-card-link", homeHtml);
        Assert.Equal(5, CountOccurrences(homeHtml, "stitch-product-card"));
        Assert.Contains("name=\"returnUrl\" value=\"/Cart\"", homeHtml);

        foreach (var hiddenProductSlug in HiddenProductSlugs)
        {
            Assert.DoesNotContain($"/Products/{hiddenProductSlug}", productsHtml);
            Assert.DoesNotContain($"/Products/{hiddenProductSlug}", categoryHtml);
            Assert.DoesNotContain($"/Products/{hiddenProductSlug}", homeHtml);
        }

        var hiddenDetailResponse = await client.GetAsync($"/Products/{HiddenProductSlugs[0]}");
        Assert.Equal(HttpStatusCode.NotFound, hiddenDetailResponse.StatusCode);
    }

    [Fact]
    public async Task CategoryPages_KeepVideosInHeroOnly_AndUseSixteenByNineHeroFrame()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient();

        var categoriesHtml = await client.GetStringAsync("/Categories");
        var categoryDetailHtml = await client.GetStringAsync("/Categories/Orthopedic");
        var css = await client.GetStringAsync("/css/site.css");
        var productGridHtml = ExtractBetween(categoryDetailHtml, "<div class=\"product-grid\">", "</section>");

        Assert.Contains("categories-hero-video", categoriesHtml);
        Assert.Contains("category-video-hero", categoriesHtml);
        Assert.Equal(1, CountOccurrences(categoriesHtml, "<video"));
        Assert.DoesNotContain("class=\"cinematic-video\"", categoriesHtml);
        Assert.Contains("category-video-hero", ExtractBetween(categoriesHtml, "<section class=\"shell section-block category-video-hero\">", "</section>"));
        Assert.Contains(".categories-hero-video", css);
        Assert.Contains("aspect-ratio: 16 / 9;", css);

        Assert.Contains("category-hero-media", categoryDetailHtml);
        Assert.DoesNotContain("<video", productGridHtml);
    }

    [Fact]
    public async Task EveryProductDetail_AndCartAdd_Work()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var products = await dbContext.Products
            .Where(product => !HiddenProductSkus.Contains(product.Sku))
            .OrderBy(product => product.Id)
            .ToArrayAsync();

        foreach (var product in products)
        {
            var detailResponse = await client.GetAsync($"/Products/{product.Slug}");
            var detailHtml = await detailResponse.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
            Assert.Contains(product.Name, detailHtml);

            var idDetailResponse = await client.GetAsync($"/Products/Details/{product.Id}");
            var idDetailHtml = await idDetailResponse.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, idDetailResponse.StatusCode);
            Assert.Contains(product.Name, idDetailHtml);

            if (product.StockQuantity <= 0)
            {
                continue;
            }

            using var addRequest = new HttpRequestMessage(HttpMethod.Post, $"/Cart/Add/{product.Id}")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["quantity"] = "1",
                    ["returnUrl"] = "/Cart"
                })
            };

            var addResponse = await client.SendAsync(addRequest);
            Assert.Equal(HttpStatusCode.Redirect, addResponse.StatusCode);
            Assert.Equal("/Cart", addResponse.Headers.Location?.ToString());
        }
    }

    [Fact]
    public async Task CustomerCheckout_CreatesOrder_AndAdminAlert()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var product = await factory.GetProductAsync("General");
        var beforeOrderAlerts = await factory.GetAdminNotificationCountAsync("Order");

        await LoginAsync(client, "/Account/Login", "checkout.customer@example.com", "anything");

        using (var addRequest = new HttpRequestMessage(HttpMethod.Post, $"/Cart/Add/{product.Id}"))
        {
            addRequest.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["quantity"] = "2",
                ["returnUrl"] = $"/Products/{product.Slug}"
            });
            await client.SendAsync(addRequest);
        }

        var checkoutContent = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Checkout.CustomerName"] = "MHK Customer",
            ["Checkout.CustomerEmail"] = IdentitySeedData.CustomerEmail,
            ["Checkout.Organization"] = "QA Surgical Center",
            ["Checkout.Department"] = "Clinical Buying",
            ["Checkout.Phone"] = "+92 300 5550000",
            ["Checkout.TaxId"] = "PK-NTN-1234567",
            ["Checkout.AddressLine1"] = "100 Clinical Road",
            ["Checkout.City"] = "Karachi",
            ["Checkout.Region"] = "Sindh",
            ["Checkout.PostalCode"] = "75500",
            ["Checkout.Country"] = "Pakistan",
            ["Checkout.PaymentMethod"] = "Manual Bank Transfer",
            ["Checkout.OrderNotes"] = "QA checkout order"
        });

        var response = await client.PostAsync("/Checkout", checkoutContent);
        var html = await response.Content.ReadAsStringAsync();
        var latestOrder = await factory.GetLatestOrderAsync();
        var ordersHtml = await client.GetStringAsync("/Account/Orders");
        var afterOrderAlerts = await factory.GetAdminNotificationCountAsync("Order");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(latestOrder.OrderNumber, html);
        Assert.Contains(latestOrder.TrackingNumber, html);
        Assert.Contains(latestOrder.OrderNumber, ordersHtml);
        Assert.True(afterOrderAlerts > beforeOrderAlerts);
    }

    [Fact]
    public async Task CustomerReview_Submission_CreatesAdminReviewAlert()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });
        var product = await factory.GetFirstProductAsync();
        var beforeAlerts = await factory.GetAdminNotificationCountAsync("Review");

        await LoginAsync(client, "/Account/Login", "review.customer@example.com", "anything");

        var reviewContent = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["ReviewForm.ProductId"] = product.Id.ToString(),
            ["ReviewForm.Rating"] = "5",
            ["ReviewForm.Title"] = "QA review",
            ["ReviewForm.Comment"] = "Review flow is connected and working."
        });

        var response = await client.PostAsync($"/Products/{product.Slug}/Reviews", reviewContent);
        var afterAlerts = await factory.GetAdminNotificationCountAsync("Review");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.True(afterAlerts > beforeAlerts);
    }

    [Fact]
    public async Task AdminCanEditProduct_AndChangesAppearOnStorefront()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var product = await factory.GetProductAsync();
        var updatedName = $"{product.Name} QA";

        await LoginAsync(client, "/Account/Login", IdentitySeedData.AdminEmail, IdentitySeedData.AdminPassword);

        var editContent = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Id"] = product.Id.ToString(),
            ["Input.CategoryId"] = product.CategoryId.ToString(),
            ["Input.Name"] = updatedName,
            ["Input.Slug"] = product.Slug,
            ["Input.Sku"] = product.Sku,
            ["Input.Badge"] = product.Badge,
            ["Input.ShortDescription"] = product.ShortDescription,
            ["Input.LongDescription"] = product.LongDescription,
            ["Input.Price"] = product.Price.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Input.CompareAtPrice"] = product.CompareAtPrice?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
            ["Input.StockQuantity"] = product.StockQuantity.ToString(),
            ["Input.Material"] = product.Material,
            ["Input.SterilizationMethod"] = product.SterilizationMethod,
            ["Input.ComplianceNotes"] = product.ComplianceNotes,
            ["Input.ClinicalApplication"] = product.ClinicalApplication,
            ["Input.Highlights"] = product.Highlights,
            ["Input.Packaging"] = product.Packaging,
            ["Input.LeadTimeDays"] = product.LeadTimeDays.ToString(),
            ["Input.Featured"] = product.Featured ? "true" : "false",
            ["Input.ImageUrl"] = product.ImageUrl
        });

        var response = await client.PostAsync($"/admin/products/edit/{product.Id}", editContent);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        using var storefrontClient = factory.CreateClient();
        var html = await storefrontClient.GetStringAsync($"/Products/{product.Slug}");
        Assert.Contains(updatedName, html);
    }

    [Fact]
    public async Task AdminCanReplaceProductMedia_AndSaveProductChanges()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var product = await factory.GetProductAsync();
        var originalMedia = product.ImageUrl
            .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var removedMedia = originalMedia.First();
        var updatedName = $"{product.Name} Media QA";

        await LoginAsync(client, "/Account/Login", IdentitySeedData.AdminEmail, IdentitySeedData.AdminPassword);

        using var editContent = new MultipartFormDataContent();
        AddProductFormFields(editContent, product, updatedName);
        editContent.Add(new StringContent(product.ImageUrl), "Input.ImageUrl");
        editContent.Add(new StringContent(removedMedia), "Input.RemovedMediaUrls");
        editContent.Add(new ByteArrayContent([0x89, 0x50, 0x4E, 0x47]), "Input.ImageFiles", "replacement-one.png");
        editContent.Add(new ByteArrayContent([0x89, 0x50, 0x4E, 0x47]), "Input.ImageFiles", "replacement-two.png");

        var response = await client.PostAsync($"/admin/products/edit/{product.Id}", editContent);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var savedProduct = await dbContext.Products
            .Include(existingProduct => existingProduct.Images)
            .SingleAsync(existingProduct => existingProduct.Id == product.Id);

        Assert.Equal(updatedName, savedProduct.Name);
        Assert.DoesNotContain(removedMedia, savedProduct.ImageUrl, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(savedProduct.Images, image => string.Equals(image.ImageUrl, removedMedia, StringComparison.OrdinalIgnoreCase));
        Assert.Contains(".png", savedProduct.ImageUrl, StringComparison.OrdinalIgnoreCase);
        Assert.True(savedProduct.Images.Count >= originalMedia.Length + 1);
    }

    [Fact]
    public async Task ValidationPage_ReportsSuccess()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient();

        await LoginAsync(client, "/Account/Login", IdentitySeedData.AdminEmail, IdentitySeedData.AdminPassword);

        var html = await client.GetStringAsync("/system/validation");

        Assert.Contains("All checks passed", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Attention Needed", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AdminNavigationRoutes_LoadAfterLogin()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient();

        await LoginAsync(client, "/Account/Login", IdentitySeedData.AdminEmail, IdentitySeedData.AdminPassword);

        var adminRoutes = new[]
        {
            "/admin",
            "/admin/products",
            "/admin/categories",
            "/admin/orders",
            "/admin/returns",
            "/admin/inventory",
            "/admin/procurement",
            "/admin/sterilization",
            "/admin/logistics",
            "/admin/analytics",
            "/admin/notifications",
            "/admin/settings/payment",
            "/admin/profile",
            "/system/page-map",
            "/system/validation"
        };

        foreach (var route in adminRoutes)
        {
            var response = await client.GetAsync(route);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task AdminDashboard_RendersThemeToggle()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient();

        await LoginAsync(client, "/Account/Login", IdentitySeedData.AdminEmail, IdentitySeedData.AdminPassword);

        var html = await client.GetStringAsync("/admin");

        Assert.Contains("data-theme-toggle", html);
    }

    [Fact]
    public async Task UnifiedLogin_Redirects_Admin_And_Customer_ToTheirDashboards()
    {
        await using var adminFactory = new MhkSurginovaWebApplicationFactory();
        using var adminClient = adminFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var adminResponse = await adminClient.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = IdentitySeedData.AdminEmail,
            ["Password"] = IdentitySeedData.AdminPassword,
            ["RememberMe"] = "false"
        }));

        Assert.Equal(HttpStatusCode.Redirect, adminResponse.StatusCode);
        Assert.Equal("/Admin/Dashboard", adminResponse.Headers.Location?.ToString());

        await using var customerFactory = new MhkSurginovaWebApplicationFactory();
        using var customerClient = customerFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var customerResponse = await customerClient.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "walk.in.customer@example.com",
            ["Password"] = "anything",
            ["RememberMe"] = "false"
        }));

        Assert.Equal(HttpStatusCode.Redirect, customerResponse.StatusCode);
        Assert.Equal("/User/Dashboard", customerResponse.Headers.Location?.ToString());
    }

    [Fact]
    public async Task CustomerLogin_AcceptsAnyNonEmptyIdAndPassword_AndKeepsAdminProtected()
    {
        await using var customerFactory = new MhkSurginovaWebApplicationFactory();
        using var customerClient = customerFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var customerResponse = await customerClient.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "new-customer-id",
            ["Password"] = "123",
            ["RememberMe"] = "false"
        }));

        Assert.Equal(HttpStatusCode.Redirect, customerResponse.StatusCode);
        Assert.Equal("/User/Dashboard", customerResponse.Headers.Location?.ToString());

        await using var adminFactory = new MhkSurginovaWebApplicationFactory();
        using var adminClient = adminFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var adminResponse = await adminClient.PostAsync("/admin/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = IdentitySeedData.AdminEmail,
            ["Password"] = "wrong-password",
            ["RememberMe"] = "false"
        }));
        var adminHtml = await adminResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, adminResponse.StatusCode);
        Assert.Contains("Invalid email or password.", adminHtml);
    }

    [Fact]
    public async Task BuyNow_UsesSelectedQuantity_InCheckout()
    {
        await using var factory = new MhkSurginovaWebApplicationFactory();
        using var client = factory.CreateClient();
        var product = await factory.GetProductAsync("General");

        await LoginAsync(client, "/Account/Login", "buy.now.customer@example.com", "anything");

        using var request = new HttpRequestMessage(HttpMethod.Post, $"/Cart/BuyNow/{product.Id}")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["quantity"] = "3"
            })
        };

        var response = await client.SendAsync(request);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains($"{product.Name} x 3", html);
    }

    private static async Task LoginAsync(HttpClient client, string path, string email, string password)
    {
        var response = await client.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
            ["RememberMe"] = "false"
        }));

        Assert.True(response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Redirect);
    }

    private static void AddProductFormFields(MultipartFormDataContent content, Product product, string updatedName)
    {
        var fields = new Dictionary<string, string>
        {
            ["Input.Id"] = product.Id.ToString(),
            ["Input.CategoryId"] = product.CategoryId.ToString(),
            ["Input.Name"] = updatedName,
            ["Input.Slug"] = product.Slug,
            ["Input.Sku"] = product.Sku,
            ["Input.Badge"] = product.Badge,
            ["Input.ShortDescription"] = product.ShortDescription,
            ["Input.LongDescription"] = product.LongDescription,
            ["Input.Price"] = product.Price.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Input.CompareAtPrice"] = product.CompareAtPrice?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
            ["Input.StockQuantity"] = product.StockQuantity.ToString(),
            ["Input.Material"] = product.Material,
            ["Input.SterilizationMethod"] = product.SterilizationMethod,
            ["Input.ComplianceNotes"] = product.ComplianceNotes,
            ["Input.ClinicalApplication"] = product.ClinicalApplication,
            ["Input.Highlights"] = product.Highlights,
            ["Input.Packaging"] = product.Packaging,
            ["Input.LeadTimeDays"] = product.LeadTimeDays.ToString(),
            ["Input.Featured"] = product.Featured ? "true" : "false"
        };

        foreach (var field in fields)
        {
            content.Add(new StringContent(field.Value), field.Key);
        }
    }

    private static int CountOccurrences(string value, string search)
    {
        var count = 0;
        var index = 0;
        while ((index = value.IndexOf(search, index, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            count++;
            index += search.Length;
        }

        return count;
    }

    private static string ExtractBetween(string value, string start, string end)
    {
        var startIndex = value.IndexOf(start, StringComparison.OrdinalIgnoreCase);
        if (startIndex < 0)
        {
            return string.Empty;
        }

        var endIndex = value.IndexOf(end, startIndex, StringComparison.OrdinalIgnoreCase);
        return endIndex < 0 ? value[startIndex..] : value[startIndex..endIndex];
    }
}
