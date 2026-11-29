// Автотест = те же шаги, что делаются руками в Remix (deploy -> register -> get -> update -> delete -> своя функция)
const assert = require("assert");
const { ethers } = require("hardhat");

describe("EmployeeRegistry (вариант 2)", function () {
  let c, admin, other;
  before(async () => {
    [admin, other] = await ethers.getSigners();
    const F = await ethers.getContractFactory("EmployeeRegistry");
    c = await F.deploy("My Company");              // Deploy: конструктор принимает название фирмы
    await c.waitForDeployment();
    console.log("    [Deploy] companyName =", await c.companyName(), "| admin =", await c.admin());
  });

  it("registerEmployee + getEmployee", async () => {
    await (await c.registerEmployee("Иванов", "Иван", 1990, "Инженер", 5, 1000)).wait();
    await (await c.registerEmployee("Петрова", "Анна", 1985, "Менеджер", 10, 1500)).wait();
    await (await c.registerEmployee("Сидоров", "Олег", 1995, "Инженер", 2, 800)).wait();
    const e = await c.getEmployee(1);
    console.log("    [getEmployee(1)]", e.toString());
    assert.equal(e[0], "Иванов"); assert.equal(e[5], 1000n);
    assert.equal(await c.getEmployeeCount(), 3n);
  });

  it("только admin регистрирует (require/onlyAdmin)", async () => {
    await assert.rejects(c.connect(other).registerEmployee("Х", "Х", 1990, "Х", 1, 1), /Only admin/);
    await assert.rejects(c.registerEmployee("", "Имя", 1990, "Д", 1, 1), /Last name cannot be empty/);
    await assert.rejects(c.registerEmployee("Ф", "И", 1800, "Д", 1, 1), /Invalid birth year/);
    await assert.rejects(c.registerEmployee("Ф", "И", 1990, "Д", 1, 0), /Salary must be positive/);
  });

  it("updateEmployee / deleteEmployee / getAllEmployees", async () => {
    await (await c.updateEmployee(1, "Иванов", "Иван", 1990, "Ведущий инженер", 6, 1200)).wait();
    assert.equal((await c.getEmployee(1))[3], "Ведущий инженер");
    await (await c.deleteEmployee(3)).wait();
    await assert.rejects(c.getEmployee(3), /Employee does not exist/);
    const all = await c.getAllEmployees();
    console.log("    [getAllEmployees] ids =", all[0].toString(), "| lastNames =", all[1].toString(), "| salaries =", all[4].toString());
    assert.equal(all[0].length, 2);
    assert.equal(await c.getEmployeeCount(), 2n);
  });

  it("своя функция: raiseSalary / getAverageSalary / getAge", async () => {
    await (await c.raiseSalary(2, 10)).wait();                 // 1500 + 10% = 1650
    assert.equal((await c.getEmployee(2))[5], 1650n);
    assert.equal(await c.getAverageSalary(), (1200n + 1650n) / 2n);
    console.log("    [raiseSalary(2,10)] salary =", (await c.getEmployee(2))[5].toString(), "| average =", (await c.getAverageSalary()).toString());
    assert.equal(await c.getAge(2, 2026), 41n);
    await assert.rejects(c.raiseSalary(2, 0), /Percent must be 1..100/);
    await assert.rejects(c.connect(other).raiseSalary(2, 5), /Only admin/);
  });

  it("админ-функции и getEmployeeByAddress", async () => {
    // как в методичке: к адресу msg.sender привязан id последней регистрации (#3), а он удалён -> false
    assert.equal(await c.isEmployeeRegistered(admin.address), false);
    await (await c.setCompanyName("New Company")).wait();
    assert.equal(await c.companyName(), "New Company");
    await (await c.changeAdmin(other.address)).wait();
    assert.equal(await c.admin(), other.address);
  });

  it("ExtendedEmployeeRegistry (наследование)", async () => {
    const F = await ethers.getContractFactory("ExtendedEmployeeRegistry");
    const x = await F.deploy("My Company", "IT");
    await x.registerEmployee("Иванов", "Иван", 1990, "Инженер", 5, 1000);
    assert.equal(await x.department(), "IT");
    assert.equal(await x.getEmployeeWithPosition(1, "Инженер"), true);
    assert.equal(await x.getEmployeeWithPosition(1, "Менеджер"), false);
  });
});
