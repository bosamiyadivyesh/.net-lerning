using PlacementDashboard.Models;

namespace PlacementDashboard.Data;

public static class SeedData
{
    public static void Initialize(PlacementDb db)
    {
        if (db.Placements.Any()) return;

        db.Placements.AddRange(
            new Placement { StudentName = "Aarav Patel", EnrollmentNo = "MU2024001", Department = "Computer Engineering", Email = "aarav@example.com", CompanyName = "TCS", PackageLpa = 4.5m, Status = "Placed", PlacementDate = new DateTime(2025, 6, 12) },
            new Placement { StudentName = "Diya Shah", EnrollmentNo = "MU2024002", Department = "Information Technology", Email = "diya@example.com", CompanyName = "Infosys", PackageLpa = 5.2m, Status = "Placed", PlacementDate = new DateTime(2025, 6, 18) },
            new Placement { StudentName = "Rohan Mehta", EnrollmentNo = "MU2024003", Department = "Computer Engineering", Email = "rohan@example.com", Status = "Not Placed" },
            new Placement { StudentName = "Isha Joshi", EnrollmentNo = "MU2024004", Department = "Electronics", Email = "isha@example.com", CompanyName = "Wipro", PackageLpa = 3.8m, Status = "Placed", PlacementDate = new DateTime(2025, 7, 2) },
            new Placement { StudentName = "Krish Desai", EnrollmentNo = "MU2024005", Department = "Mechanical", Email = "krish@example.com", Status = "Not Placed" }
        );
        db.SaveChanges();
    }
}
