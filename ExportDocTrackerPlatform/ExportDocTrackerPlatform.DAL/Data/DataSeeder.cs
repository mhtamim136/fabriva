using ExportDocTrackerPlatform.DAL.EF;
using ExportDocTrackerPlatform.DAL.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace ExportDocTrackerPlatform.DAL.Data
{
    public static class DataSeeder
    {
        public static readonly Guid AdminUserId = Guid.Parse("202601a4-7e3b-4c91-9b20-8f4d1e2a0001");
        public static readonly Guid ExporterUserId = Guid.Parse("202602b8-5d1f-4a73-8e42-7c9a3b5f0002");
        public static readonly Guid BuyerUserId = Guid.Parse("202603c9-2a6e-4f18-a614-5d8e9c1b0003");
        public static readonly Guid BankUserId = Guid.Parse("202604d2-8f3c-4b57-9129-3a7f6e4d0004");

        public static readonly Guid NordicBuyerId = Guid.Parse("2026b1e7-4c9a-4d21-8356-9a2f7b1c0101");
        public static readonly Guid DomesticBankId = Guid.Parse("2026a1b2-4e8c-4a19-9f01-1c3d5e7a0401");
        public static readonly Guid ForeignBankId = Guid.Parse("2026a2b3-7f1d-4b28-8e02-2d4f6a8b0402");
        public static readonly Guid NordicOrderId = Guid.Parse("2026e2f5-9a1b-4e83-b472-6c8d4a3e0201");
        public static readonly Guid NordicShipmentId = Guid.Parse("2026c3a8-6b4d-4f92-9581-4e7b2d9f0301");

        public static async Task SeedAsync(IServiceProvider serviceProvider, bool allowDemoAccounts = false, bool autoMigrate = false)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

            if (autoMigrate)
            {
                await context.Database.MigrateAsync();
            }

            if (!allowDemoAccounts)
            {
                // Production mode: never seed hardcoded demo passwords. Only backfill legacy ownership if users exist.
                var defaultExporterExists = await context.Users.AnyAsync(u => u.id == ExporterUserId);
                if (defaultExporterExists)
                {
                    var unowned = await context.ExportOrders.Where(o => o.exporter_user_id == null).ToListAsync();
                    if (unowned.Count > 0)
                    {
                        foreach (var o in unowned)
                        {
                            o.exporter_user_id = ExporterUserId;
                        }
                        await context.SaveChangesAsync();
                    }
                }
                return;
            }

            var seedUsers = new (Guid UserId, Guid ProfileId, string Name, string Email, string Password, UserRole Role, string FirstName, string LastName, string Address)[]
            {
                (
                    AdminUserId,
                    Guid.Parse("2026f1a4-7e3b-4c91-9b20-8f4d1e2a0101"),
                    "Tariq Mahmud",
                    "tariq.admin@gmail.com",
                    "Admin@123",
                    UserRole.Admin,
                    "Tariq",
                    "Mahmud",
                    "Dhaka Port Authority, Bangladesh"
                ),
                (
                    ExporterUserId,
                    Guid.Parse("2026f2b8-5d1f-4a73-8e42-7c9a3b5f0102"),
                    "Arif Rahman",
                    "arif.exporter@gmail.com",
                    "Exporter@123",
                    UserRole.Exporter,
                    "Arif",
                    "Rahman",
                    "Gazipur Industrial Zone, Dhaka"
                ),
                (
                    BuyerUserId,
                    Guid.Parse("2026f3c9-2a6e-4f18-a614-5d8e9c1b0103"),
                    "Erik Lindqvist",
                    "erik.buyer@gmail.com",
                    "Buyer@123",
                    UserRole.Buyer,
                    "Erik",
                    "Lindqvist",
                    "Gothenburg, Sweden"
                ),
                (
                    BankUserId,
                    Guid.Parse("2026f4d2-8f3c-4b57-9129-3a7f6e4d0104"),
                    "Nusrat Jahan",
                    "nusrat.bank@gmail.com",
                    "Bank@123",
                    UserRole.Bank,
                    "Nusrat",
                    "Jahan",
                    "Motijheel Trade Finance, Dhaka"
                )
            };

            foreach (var item in seedUsers)
            {
                var existingUser = await context.Users
                    .Include(u => u.UserProfile)
                    .FirstOrDefaultAsync(u => u.id == item.UserId || u.email == item.Email);

                if (existingUser == null)
                {
                    var user = new User
                    {
                        id = item.UserId,
                        name = item.Name,
                        email = item.Email,
                        role = item.Role
                    };
                    user.password = passwordHasher.HashPassword(user, item.Password);

                    user.UserProfile = new UserProfile
                    {
                        id = item.ProfileId,
                        first_name = item.FirstName,
                        last_name = item.LastName,
                        address = item.Address,
                        user_id = user.id
                    };

                    context.Users.Add(user);
                }
                else if (existingUser.UserProfile == null)
                {
                    context.Profiles.Add(new UserProfile
                    {
                        id = item.ProfileId,
                        first_name = item.FirstName,
                        last_name = item.LastName,
                        address = item.Address,
                        user_id = existingUser.id
                    });
                }
            }

            await context.SaveChangesAsync();

            var buyer = await context.Buyers
                .FirstOrDefaultAsync(b => b.id == NordicBuyerId || b.user_id == BuyerUserId);

            if (buyer == null)
            {
                buyer = new Buyer
                {
                    id = NordicBuyerId,
                    user_id = BuyerUserId,
                    exporter_user_id = ExporterUserId,
                    name = "Nordic Apparel AB",
                    country = "Sweden",
                    email = "orders@nordicapparel.se",
                    contact_person = "Erik Lindqvist"
                };
                context.Buyers.Add(buyer);
                await context.SaveChangesAsync();
            }
            else if (!buyer.exporter_user_id.HasValue)
            {
                buyer.exporter_user_id = ExporterUserId;
                await context.SaveChangesAsync();
            }

            // Seed fictitious domestic advising bank and foreign issuing bank
            var domesticBank = await context.Banks
                .FirstOrDefaultAsync(b => b.id == DomesticBankId || b.user_id == BankUserId);

            if (domesticBank == null)
            {
                domesticBank = new Bank
                {
                    id = DomesticBankId,
                    user_id = BankUserId,
                    name = "Bengal Horizon Trade Bank",
                    swift_bic = "BHTBBD00XXX",
                    country = "Bangladesh",
                    bank_type = BankType.AdvisingDomestic
                };
                context.Banks.Add(domesticBank);
                await context.SaveChangesAsync();
            }

            var foreignBank = await context.Banks
                .FirstOrDefaultAsync(b => b.id == ForeignBankId || b.swift_bic == "FCBASE00XXX");

            if (foreignBank == null)
            {
                foreignBank = new Bank
                {
                    id = ForeignBankId,
                    user_id = null,
                    name = "Fjord Commerce Bank AB",
                    swift_bic = "FCBASE00XXX",
                    country = "Sweden",
                    bank_type = BankType.IssuingForeign
                };
                context.Banks.Add(foreignBank);
                await context.SaveChangesAsync();
            }

            var order = await context.ExportOrders
                .FirstOrDefaultAsync(o => o.id == NordicOrderId || o.order_number == "EXP-2027-0142");

            if (order == null)
            {
                order = new ExportOrder
                {
                    id = NordicOrderId,
                    order_number = "EXP-2027-0142",
                    buyer_id = buyer.id,
                    advising_bank_id = domesticBank.id,
                    issuing_bank_name = foreignBank.name,
                    issuing_swift_bic = foreignBank.swift_bic,
                    product_description = "Men's 100% Cotton Crew-Neck T-Shirt (Assorted Sizes)",
                    quantity = 10000,
                    total_amount = 48000.00m,
                    order_date = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc),
                    status = OrderStatus.Pending
                };
                context.ExportOrders.Add(order);
                await context.SaveChangesAsync();
            }

            // Backfill legacy orders created before advising_bank_id existed
            var unassignedOrders = await context.ExportOrders
                .Where(o => o.advising_bank_id == null)
                .ToListAsync();

            if (unassignedOrders.Count > 0)
            {
                foreach (var legacyOrder in unassignedOrders)
                {
                    legacyOrder.advising_bank_id = domesticBank.id;
                    if (string.IsNullOrWhiteSpace(legacyOrder.issuing_bank_name))
                    {
                        legacyOrder.issuing_bank_name = foreignBank.name;
                    }
                    if (string.IsNullOrWhiteSpace(legacyOrder.issuing_swift_bic))
                    {
                        legacyOrder.issuing_swift_bic = foreignBank.swift_bic;
                    }
                }
                await context.SaveChangesAsync();
            }

            var shipment = await context.Shipments
                .Include(s => s.ShipmentDocuments)
                .FirstOrDefaultAsync(s => s.id == NordicShipmentId || s.shipment_number == "SHP-2027-0087");

            if (shipment == null)
            {
                shipment = new Shipment
                {
                    id = NordicShipmentId,
                    shipment_number = "SHP-2027-0087",
                    export_order_id = order.id,
                    bl_number = "MSCU-DAC-884120",
                    vessel = "MSC Bangladesh Express",
                    port_of_loading = "Chattogram",
                    port_of_discharge = "Gothenburg",
                    etd = new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc),
                    status = ShipmentStatus.Created
                };

                foreach (var docType in Enum.GetValues<DocumentType>())
                {
                    shipment.ShipmentDocuments.Add(new ShipmentDocument
                    {
                        id = Guid.NewGuid(),
                        shipment_id = shipment.id,
                        document_type = docType,
                        status = ChecklistStatus.Pending,
                        document_id = null
                    });
                }

                context.Shipments.Add(shipment);
                await context.SaveChangesAsync();
            }
            else
            {
                var existingTypes = shipment.ShipmentDocuments.Select(sd => sd.document_type).ToHashSet();
                var addedMissing = false;
                foreach (var docType in Enum.GetValues<DocumentType>())
                {
                    if (!existingTypes.Contains(docType))
                    {
                        context.ShipmentDocuments.Add(new ShipmentDocument
                        {
                            id = Guid.NewGuid(),
                            shipment_id = shipment.id,
                            document_type = docType,
                            status = ChecklistStatus.Pending,
                            document_id = null
                        });
                        addedMissing = true;
                    }
                }
                if (addedMissing)
                {
                    await context.SaveChangesAsync();
                }
            }

            // Backfill legacy orders missing exporter ownership
            var legacyUnownedOrders = await context.ExportOrders
                .Where(o => o.exporter_user_id == null)
                .ToListAsync();
            if (legacyUnownedOrders.Count > 0)
            {
                foreach (var legacyOrder in legacyUnownedOrders)
                {
                    legacyOrder.exporter_user_id = ExporterUserId;
                }
                await context.SaveChangesAsync();
            }

            // Enqueue any existing pending ledger sync documents into LedgerOutbox
            var pendingDocs = await context.Documents
                .Include(d => d.AttestedByUser)
                .Where(d => !d.is_replaced && (d.ledger_status != LedgerStatus.Registered || (d.attest_status == AttestStatus.Attested && d.attest_tx_id == null)))
                .ToListAsync();

            if (pendingDocs.Count > 0)
            {
                var activeOutbox = await context.LedgerOutbox
                    .Where(o => o.status == LedgerOutboxStatus.Pending || o.status == LedgerOutboxStatus.Processing)
                    .Select(o => new { o.event_type, o.entity_id })
                    .ToListAsync();

                var activeSet = activeOutbox.Select(x => (x.event_type, x.entity_id)).ToHashSet();
                var now = DateTime.UtcNow;
                var addedOutbox = false;

                foreach (var doc in pendingDocs)
                {
                    if (doc.ledger_status != LedgerStatus.Registered
                        && !activeSet.Contains((LedgerOutboxEventType.RegisterDocument, doc.id)))
                    {
                        context.LedgerOutbox.Add(new LedgerOutbox
                        {
                            id = Guid.NewGuid(),
                            aggregate_id = doc.shipment_id,
                            event_type = LedgerOutboxEventType.RegisterDocument,
                            entity_id = doc.id,
                            payload_json = JsonSerializer.Serialize(new
                            {
                                shipmentId = doc.shipment_id,
                                documentType = doc.document_type.ToString(),
                                fileHash = doc.file_hash,
                                uploadedBy = doc.uploaded_by
                            }),
                            status = LedgerOutboxStatus.Pending,
                            next_retry_at = now,
                            created_at = now
                        });
                        addedOutbox = true;
                    }

                    if (doc.attest_status == AttestStatus.Attested
                        && string.IsNullOrWhiteSpace(doc.attest_tx_id)
                        && !activeSet.Contains((LedgerOutboxEventType.AttestDocument, doc.id)))
                    {
                        var issuerRole = doc.AttestedByUser?.role
                            ?? (doc.document_type == DocumentType.LC ? UserRole.Bank : UserRole.Admin);
                        var issuerId = doc.attested_by ?? doc.uploaded_by;

                        context.LedgerOutbox.Add(new LedgerOutbox
                        {
                            id = Guid.NewGuid(),
                            aggregate_id = doc.shipment_id,
                            event_type = LedgerOutboxEventType.AttestDocument,
                            entity_id = doc.id,
                            payload_json = JsonSerializer.Serialize(new
                            {
                                attestedBy = issuerId,
                                role = issuerRole.ToString()
                            }),
                            status = LedgerOutboxStatus.Pending,
                            next_retry_at = now,
                            created_at = now
                        });
                        addedOutbox = true;
                    }
                }

                if (addedOutbox)
                {
                    await context.SaveChangesAsync();
                }
            }
        }
    }
}
