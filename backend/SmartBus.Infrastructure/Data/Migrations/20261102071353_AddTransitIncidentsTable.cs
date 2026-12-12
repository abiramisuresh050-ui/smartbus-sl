using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartBus.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTransitIncidentsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TransitIncidents",
                columns: table => new
                {
                    IncidentId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IncidentType = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    AffectedRouteId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AffectedBusId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ReportedByDriverId = table.Column<int>(type: "int", nullable: true),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    ExpectedDelayMinutes = table.Column<int>(type: "int", nullable: true),
                    IsPublicBroadcast = table.Column<bool>(type: "bit", nullable: false),
                    BroadcastHeadline = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ResolutionNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ReportedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ResolvedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedByAdminId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransitIncidents", x => x.IncidentId);
                    table.ForeignKey(
                        name: "FK_TransitIncidents_Buses_AffectedBusId",
                        column: x => x.AffectedBusId,
                        principalTable: "Buses",
                        principalColumn: "BusId",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_TransitIncidents_Drivers_ReportedByDriverId",
                        column: x => x.ReportedByDriverId,
                        principalTable: "Drivers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                    table.ForeignKey(
                        name: "FK_TransitIncidents_Routes_AffectedRouteId",
                        column: x => x.AffectedRouteId,
                        principalTable: "Routes",
                        principalColumn: "RouteId",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TransitIncidents_AffectedBusId",
                table: "TransitIncidents",
                column: "AffectedBusId");

            migrationBuilder.CreateIndex(
                name: "IX_TransitIncidents_AffectedRouteId",
                table: "TransitIncidents",
                column: "AffectedRouteId");

            migrationBuilder.CreateIndex(
                name: "IX_TransitIncidents_ReportedByDriverId",
                table: "TransitIncidents",
                column: "ReportedByDriverId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TransitIncidents");
        }
    }
}
