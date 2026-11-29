// SPDX-License-Identifier: MIT
pragma solidity ^0.8.19;

// Лабораторная работа 7, вариант 2: справочник сотрудников фирмы
// (фамилия, имя, год рождения, должность, стаж, оклад).
// Структура контракта повторяет образец StudentRegistry из методички.
contract EmployeeRegistry {
    // ============================================================
    // DATA STRUCTURES
    // ============================================================
    struct Employee {
        string lastName;    // фамилия
        string firstName;   // имя
        uint256 birthYear;  // год рождения
        string position;    // должность
        uint256 experience; // стаж (лет)
        uint256 salary;     // оклад
        bool isActive;      // запись действующая (не удалена)
    }

    // ============================================================
    // STATE VARIABLES
    // ============================================================
    address public admin;                 // администратор справочника
    string public companyName;            // название фирмы
    uint256 public employeeCount;         // сколько записей создано (id растут с 1)
    mapping(uint256 => Employee) public employees;
    mapping(address => uint256) public employeeIdByAddress;

    // ============================================================
    // EVENTS
    // ============================================================
    event EmployeeRegistered(uint256 indexed employeeId, string lastName);
    event EmployeeUpdated(uint256 indexed employeeId, string lastName);
    event EmployeeDeleted(uint256 indexed employeeId);
    event SalaryRaised(uint256 indexed employeeId, uint256 oldSalary, uint256 newSalary);

    // ============================================================
    // MODIFIERS
    // ============================================================
    modifier onlyAdmin() {
        require(msg.sender == admin, "Only admin can call this");
        _;
    }

    modifier employeeExists(uint256 _employeeId) {
        require(employees[_employeeId].isActive, "Employee does not exist");
        _;
    }

    // ============================================================
    // CONSTRUCTOR
    // ============================================================
    constructor(string memory _companyName) {
        admin = msg.sender;
        companyName = _companyName;
        employeeCount = 0;
    }

    // ============================================================
    // CORE FUNCTIONS
    // ============================================================
    function registerEmployee(
        string memory _lastName,
        string memory _firstName,
        uint256 _birthYear,
        string memory _position,
        uint256 _experience,
        uint256 _salary
    ) public onlyAdmin {
        require(bytes(_lastName).length > 0, "Last name cannot be empty");
        require(bytes(_firstName).length > 0, "First name cannot be empty");
        require(_birthYear >= 1900 && _birthYear <= 2100, "Invalid birth year");
        require(bytes(_position).length > 0, "Position cannot be empty");
        require(_experience < 100, "Invalid experience");
        require(_salary > 0, "Salary must be positive");

        employeeCount++;
        employees[employeeCount] = Employee({
            lastName: _lastName,
            firstName: _firstName,
            birthYear: _birthYear,
            position: _position,
            experience: _experience,
            salary: _salary,
            isActive: true
        });
        employeeIdByAddress[msg.sender] = employeeCount;
        emit EmployeeRegistered(employeeCount, _lastName);
    }

    function updateEmployee(
        uint256 _employeeId,
        string memory _newLastName,
        string memory _newFirstName,
        uint256 _newBirthYear,
        string memory _newPosition,
        uint256 _newExperience,
        uint256 _newSalary
    ) public onlyAdmin employeeExists(_employeeId) {
        require(bytes(_newLastName).length > 0, "Last name cannot be empty");
        require(bytes(_newFirstName).length > 0, "First name cannot be empty");
        require(_newBirthYear >= 1900 && _newBirthYear <= 2100, "Invalid birth year");
        require(bytes(_newPosition).length > 0, "Position cannot be empty");
        require(_newExperience < 100, "Invalid experience");
        require(_newSalary > 0, "Salary must be positive");

        Employee storage e = employees[_employeeId];
        e.lastName = _newLastName;
        e.firstName = _newFirstName;
        e.birthYear = _newBirthYear;
        e.position = _newPosition;
        e.experience = _newExperience;
        e.salary = _newSalary;
        emit EmployeeUpdated(_employeeId, _newLastName);
    }

    function deleteEmployee(uint256 _employeeId) public onlyAdmin employeeExists(_employeeId) {
        employees[_employeeId].isActive = false;   // запись не стирается, а помечается неактивной
        emit EmployeeDeleted(_employeeId);
    }

    // ============================================================
    // VIEW FUNCTIONS (READ ONLY)
    // ============================================================
    function getEmployee(uint256 _employeeId)
        public
        view
        employeeExists(_employeeId)
        returns (string memory, string memory, uint256, string memory, uint256, uint256, bool)
    {
        Employee memory e = employees[_employeeId];
        return (e.lastName, e.firstName, e.birthYear, e.position, e.experience, e.salary, e.isActive);
    }

    function getEmployeeByAddress(address _address)
        public
        view
        returns (uint256, string memory, string memory, string memory, uint256)
    {
        uint256 id = employeeIdByAddress[_address];
        require(id > 0 && employees[id].isActive, "Employee not found");
        Employee memory e = employees[id];
        return (id, e.lastName, e.firstName, e.position, e.salary);
    }

    function getAllEmployees()
        public
        view
        returns (uint256[] memory, string[] memory, string[] memory, string[] memory, uint256[] memory)
    {
        uint256 activeCount = 0;
        // Сначала считаем действующих сотрудников
        for (uint256 i = 1; i <= employeeCount; i++) {
            if (employees[i].isActive) {
                activeCount++;
            }
        }
        // Затем заполняем массивы
        uint256[] memory ids = new uint256[](activeCount);
        string[] memory lastNames = new string[](activeCount);
        string[] memory firstNames = new string[](activeCount);
        string[] memory positions = new string[](activeCount);
        uint256[] memory salaries = new uint256[](activeCount);
        uint256 index = 0;
        for (uint256 i = 1; i <= employeeCount; i++) {
            if (employees[i].isActive) {
                ids[index] = i;
                lastNames[index] = employees[i].lastName;
                firstNames[index] = employees[i].firstName;
                positions[index] = employees[i].position;
                salaries[index] = employees[i].salary;
                index++;
            }
        }
        return (ids, lastNames, firstNames, positions, salaries);
    }

    function getEmployeeCount() public view returns (uint256) {
        uint256 count = 0;
        for (uint256 i = 1; i <= employeeCount; i++) {
            if (employees[i].isActive) {
                count++;
            }
        }
        return count;
    }

    function isEmployeeRegistered(address _address) public view returns (bool) {
        uint256 id = employeeIdByAddress[_address];
        return id > 0 && employees[id].isActive;
    }

    // ============================================================
    // ADMIN FUNCTIONS
    // ============================================================
    function changeAdmin(address _newAdmin) public onlyAdmin {
        require(_newAdmin != address(0), "Invalid address");
        admin = _newAdmin;
    }

    function setCompanyName(string memory _newName) public onlyAdmin {
        require(bytes(_newName).length > 0, "Name cannot be empty");
        companyName = _newName;
    }

    // ============================================================
    // СВОИ ФУНКЦИИ (по заданию: "сделать свою функцию любую")
    // ============================================================

    // Повысить оклад сотрудника на заданное число процентов (1..100)
    function raiseSalary(uint256 _employeeId, uint256 _percent) public onlyAdmin employeeExists(_employeeId) {
        require(_percent > 0 && _percent <= 100, "Percent must be 1..100");
        uint256 oldSalary = employees[_employeeId].salary;
        uint256 newSalary = oldSalary + (oldSalary * _percent) / 100;
        employees[_employeeId].salary = newSalary;
        emit SalaryRaised(_employeeId, oldSalary, newSalary);
    }

    // Средний оклад по действующим сотрудникам (целая часть)
    function getAverageSalary() public view returns (uint256) {
        uint256 total = 0;
        uint256 count = 0;
        for (uint256 i = 1; i <= employeeCount; i++) {
            if (employees[i].isActive) {
                total += employees[i].salary;
                count++;
            }
        }
        require(count > 0, "No employees");
        return total / count;
    }

    // Возраст сотрудника на заданный год
    function getAge(uint256 _employeeId, uint256 _currentYear) public view employeeExists(_employeeId) returns (uint256) {
        require(_currentYear >= employees[_employeeId].birthYear, "Year is before birth");
        return _currentYear - employees[_employeeId].birthYear;
    }
}

// ============================================================
// EXTRA: наследование (как ExtendedStudentRegistry в методичке)
// ============================================================
contract ExtendedEmployeeRegistry is EmployeeRegistry {
    string public department;

    constructor(string memory _companyName, string memory _department)
        EmployeeRegistry(_companyName)
    {
        department = _department;
    }

    function setDepartment(string memory _newDepartment) public onlyAdmin {
        department = _newDepartment;
    }

    function getEmployeeWithPosition(uint256 _employeeId, string memory _position)
        public
        view
        employeeExists(_employeeId)
        returns (bool)
    {
        return keccak256(bytes(employees[_employeeId].position)) == keccak256(bytes(_position));
    }
}
