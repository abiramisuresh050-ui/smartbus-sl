using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartBus.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    // Also creates DriverAttendances: its earlier hand-written migration had no designer file, so EF
    // never ran it. TransitIncidents is already created by AddTransitIncidentsTable.
    public partial class AddGpsSourceAndDriverAttendances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "GpsLocations",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DriverAttendances",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DriverId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ShiftType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    AssignedBusId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AssignedRouteId = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ClockInAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClockOutAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TotalHoursWorked = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    OvertimeHours = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false, defaultValue: "Scheduled"),
                    AttendanceMethod = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false, defaultValue: "MobileCockpit"),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    ApprovedByAdminId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DriverAttendances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DriverAttendances_Buses_AssignedBusId",
                        column: x => x.AssignedBusId,
                        principalTable: "Buses",
                        principalColumn: "BusId");
                    table.ForeignKey(
                        name: "FK_DriverAttendances_Drivers_DriverId",
                        column: x => x.DriverId,
                        principalTable: "Drivers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DriverAttendances_Routes_AssignedRouteId",
                        column: x => x.AssignedRouteId,
                        principalTable: "Routes",
                        principalColumn: "RouteId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_DriverAttendances_AssignedBusId",
                table: "DriverAttendances",
                column: "AssignedBusId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverAttendances_AssignedRouteId",
                table: "DriverAttendances",
                column: "AssignedRouteId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverAttendances_DriverId",
                table: "DriverAttendances",
                column: "DriverId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DriverAttendances");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "GpsLocations");
        }
    }
}
