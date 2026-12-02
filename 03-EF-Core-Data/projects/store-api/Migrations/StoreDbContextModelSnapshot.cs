using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

#nullable disable

[DbContext(typeof(StoreDbContext))]
public partial class StoreDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
#pragma warning disable 612, 618
        modelBuilder.HasAnnotation("ProductVersion", "10.0.0");

        modelBuilder.Entity("Category", b =>
            {
                b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("INTEGER");

                b.Property<string>("Name")
                    .IsRequired()
                    .HasMaxLength(200)
                    .HasColumnType("TEXT");

                b.HasKey("Id");

                b.HasIndex("Name")
                    .IsUnique()
                    .HasDatabaseName("IX_Categories_Name");

                b.ToTable("Categories");
            });

        modelBuilder.Entity("Order", b =>
            {
                b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("INTEGER");

                b.Property<DateTime>("CreatedAt")
                    .HasColumnType("TEXT");

                b.Property<int>("ProductId")
                    .HasColumnType("INTEGER");

                b.Property<string>("ProductName")
                    .IsRequired()
                    .HasColumnType("TEXT");

                b.Property<int>("Quantity")
                    .HasColumnType("INTEGER");

                b.Property<decimal>("UnitPrice")
                    .HasPrecision(18, 2)
                    .HasColumnType("TEXT");

                b.HasKey("Id");

                b.HasIndex("ProductId");

                b.ToTable("Orders", (string)null, t =>
                    {
                        t.HasCheckConstraint("CK_Orders_Quantity_NonNegative", "\"Quantity\" >= 0");
                    });
            });

        modelBuilder.Entity("Product", b =>
            {
                b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("INTEGER");

                b.Property<int>("CategoryId")
                    .HasColumnType("INTEGER");

                b.Property<DateTime>("CreatedAt")
                    .HasColumnType("TEXT");

                b.Property<string>("Name")
                    .IsRequired()
                    .HasMaxLength(200)
                    .UseCollation("NOCASE")
                    .HasColumnType("TEXT");

                b.Property<decimal>("Price")
                    .HasPrecision(18, 2)
                    .HasColumnType("TEXT");

                b.Property<int>("Stock")
                    .HasColumnType("INTEGER");

                b.HasKey("Id");

                b.HasIndex("CategoryId");

                b.HasIndex("Name")
                    .HasDatabaseName("IX_Products_Name");

                b.ToTable("Products", (string)null, t =>
                    {
                        t.HasCheckConstraint("CK_Products_Price_NonNegative", "\"Price\" >= 0");
                        t.HasCheckConstraint("CK_Products_Stock_NonNegative", "\"Stock\" >= 0");
                    });
            });

        modelBuilder.Entity("Order", b =>
            {
                b.HasOne("Product", "Product")
                    .WithMany()
                    .HasForeignKey("ProductId")
                    .OnDelete(DeleteBehavior.Restrict)
                    .IsRequired();

                b.Navigation("Product");
            });

        modelBuilder.Entity("Product", b =>
            {
                b.HasOne("Category", "Category")
                    .WithMany("Products")
                    .HasForeignKey("CategoryId")
                    .OnDelete(DeleteBehavior.Restrict)
                    .IsRequired();

                b.Navigation("Category");
            });

        modelBuilder.Entity("Category", b =>
            {
                b.Navigation("Products");
            });
#pragma warning restore 612, 618
    }
}
