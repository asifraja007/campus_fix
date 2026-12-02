using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
namespace CampusFix.Data.Migrations;
[DbContext(typeof(ApplicationDbContext))]
[Migration("20261201000100_CampusDesk")]
public partial class CampusDesk : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE AspNetUsers ADD COLUMN FullName TEXT NOT NULL DEFAULT '';
            CREATE TABLE Categories (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT COLLATE NOCASE NOT NULL);
            CREATE UNIQUE INDEX IX_Categories_Name ON Categories(Name);
            CREATE TABLE Departments (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL);
            CREATE TABLE Complaints (
                Id INTEGER PRIMARY KEY AUTOINCREMENT, Title TEXT NOT NULL, Description TEXT NOT NULL, Location TEXT NOT NULL,
                CategoryId INTEGER NOT NULL REFERENCES Categories(Id) ON DELETE RESTRICT,
                DepartmentId INTEGER REFERENCES Departments(Id),
                StudentId TEXT NOT NULL REFERENCES AspNetUsers(Id) ON DELETE CASCADE,
                Created TEXT NOT NULL, Status INTEGER NOT NULL, Priority INTEGER NOT NULL,
                Image BLOB, ImageType TEXT, Revision INTEGER NOT NULL);
            CREATE INDEX IX_Complaints_CategoryId ON Complaints(CategoryId);
            CREATE INDEX IX_Complaints_DepartmentId ON Complaints(DepartmentId);
            CREATE INDEX IX_Complaints_StudentId ON Complaints(StudentId);
            CREATE INDEX IX_Complaints_Created ON Complaints(Created);
            CREATE TABLE ComplaintUpdates (Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ComplaintId INTEGER NOT NULL REFERENCES Complaints(Id) ON DELETE CASCADE,
                Actor TEXT NOT NULL, Note TEXT NOT NULL, Status INTEGER NOT NULL, Created TEXT NOT NULL);
            CREATE INDEX IX_ComplaintUpdates_ComplaintId ON ComplaintUpdates(ComplaintId);
            """);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TABLE ComplaintUpdates;
            DROP TABLE Complaints;
            DROP TABLE Departments;
            DROP TABLE Categories;
            ALTER TABLE AspNetUsers DROP COLUMN FullName;
            """);
    }
}
