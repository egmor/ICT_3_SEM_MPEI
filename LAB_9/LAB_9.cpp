#include <iostream>
#include <iomanip>
#include <algorithm>
#include <sstream>
#include <string>
#include <vector>
#include <memory>
#include <stdexcept>
#include <utility>
#include <limits>
#include <cmath>
#ifdef _WIN32
#define NOMINMAX
#include <windows.h>
#endif

class Inspector;

class Product {
private:
    std::string name_;
    double mass_;
    int id_;
    static int counter_;

    friend class Inspector;
    friend void compareMass(const Product& a, const Product& b);
    friend std::ostream& operator<<(std::ostream& os, const Product& p);
    friend std::istream& operator>>(std::istream& is, Product& p);

    bool checkMass(double m) const {
        if (m <= 0 || m > MAX_MASS || !std::isfinite(m)) return false;
        return true;
    }

    bool checkName(const std::string& n) const {
        if (n.empty()) return false;
        return true;
    }

public:

    static constexpr double MAX_MASS = 5000.0;

    Product() : name_("Без названия"), mass_(1.0), id_(++counter_) {
        std::cout << "  Конструктор (по умолчанию): Изделие №" << id_ << " | Название: " << name_ << " | Масса: " << mass_ << "кг\n";
    }

    Product(const std::string& name, double mass) : name_(name), mass_(mass), id_(++counter_) {
        if (!checkName(name_)) throw std::invalid_argument("Название не может быть пустым");
        if (!checkMass(mass_)) throw std::invalid_argument("Масса должна быть в диапазоне (0; 5000] кг");
        std::cout << "  Конструктор (с параметрами): Изделие №" << id_ << " | Название: " << name_ << " | Масса: " << mass_ << "кг\n";
    }

    Product(const Product& o) : name_(o.name_), mass_(o.mass_), id_(++counter_) {
        std::cout << "  Конструктор копирования: Изделие №" << id_ << " | Название: " << name_ << " | Масса: " << mass_ << "кг\n";
    }

    Product(Product&& o) noexcept : name_(std::move(o.name_)), mass_(o.mass_), id_(++counter_) {
        std::cout << "  Конструктор перемещения: Изделие №" << id_ << " | Название: " << name_ << " | Масса: " << mass_ << "кг\n";
    }

    virtual ~Product() { std::cout << "  Изделие №" << id_ << " удалено\n"; }

    const std::string& getName() const { return name_; }
    double getMass() const { return mass_; }
    int getId() const { return id_; }

    void setName(const std::string& n) {
        if (!checkName(n)) throw std::invalid_argument("Название не может быть пустым");
        name_ = n;
    }
    void setMass(double m) {
        if (!checkMass(m)) throw std::invalid_argument("Масса должна быть в диапазоне (0; 5000] кг");
        mass_ = m;
    }

    virtual double cost() const = 0;
    virtual void print(std::ostream& os) const = 0;

    virtual std::string type() const { return "Изделие"; }

    std::string describe() const { return "Product::describe -> изделие #" + std::to_string(id_); }
};
int Product::counter_ = 0;

std::ostream& operator<<(std::ostream& os, const Product& p) {
    p.print(os);
    return os;
}

std::istream& operator>>(std::istream& is, Product& p) {
    std::string n;
    double m = 0;
    if (is >> n >> m) {
        if (!p.checkName(n)) throw std::invalid_argument("Название не может быть пустым");
        if (!p.checkMass(m)) throw std::invalid_argument("Масса должна быть в диапазоне (0; 5000] кг");
        p.name_ = n;
        p.mass_ = m;
    }
    return is;
}

void compareMass(const Product& a, const Product& b) {
    std::cout << "  Тяжелее: " << (a.mass_ >= b.mass_ ? a.name_ : b.name_) << "\n";
}

class Inspector {
public:
    void check(const Product& p) const {
        std::cout << "  [Inspector] проверка '" << p.name_ << "' (#" << p.id_ << "), масса " << p.mass_
            << (p.mass_ > 1000 ? " — слишком тяжёлое!" : " — норма") << "\n";
    }
};

class Mechanism : virtual public Product {
private:
    int movingParts_;
    double efficiency_;

    bool checkMovingParts(int n) const {
        if (n < 0) return false;
        return true;
    }

    bool checkEfficiency(double e) const {
        if (e < 0 || e > 1 || !std::isfinite(e)) return false;
        return true;
    }

public:
    Mechanism() : Product(), movingParts_(1), efficiency_(0.5) {
        std::cout << "  Конструктор (по умолчанию): Механизм №" << getId() << " | Подвижных частей: " << movingParts_
            << " | КПД: " << efficiency_ << "\n";
    }
    Mechanism(const std::string& n, double m, int moving, double eff)
        : Product(n, m), movingParts_(moving), efficiency_(eff) {
        if (!checkMovingParts(movingParts_)) throw std::invalid_argument("Число подвижных частей < 0");
        if (!checkEfficiency(efficiency_)) throw std::invalid_argument("КПД должен быть в диапазоне [0; 1]");
        std::cout << "  Конструктор (с параметрами): Механизм №" << getId() << " | Подвижных частей: " << movingParts_
            << " | КПД: " << efficiency_ << "\n";
    }
    Mechanism(const Mechanism& o)
        : Product(o), movingParts_(o.movingParts_), efficiency_(o.efficiency_) {
        std::cout << "  Конструктор копирования: Механизм №" << getId() << " | Подвижных частей: " << movingParts_
            << " | КПД: " << efficiency_ << "\n";
    }
    Mechanism(Mechanism&& o) noexcept
        : Product(std::move(o)), movingParts_(o.movingParts_), efficiency_(o.efficiency_) {
        std::cout << "  Конструктор перемещения: Механизм №" << getId() << " | Подвижных частей: " << movingParts_
            << " | КПД: " << efficiency_ << "\n";
    }
    ~Mechanism() { std::cout << "  Механизм №" << getId() << " удалён\n"; }

    int getMovingParts() const { return movingParts_; }
    double getEfficiency() const { return efficiency_; }
    void setMovingParts(int n) {
        if (!checkMovingParts(n)) throw std::invalid_argument("Число подвижных частей < 0");
        movingParts_ = n;
    }
    void setEfficiency(double e) {
        if (!checkEfficiency(e)) throw std::invalid_argument("КПД должен быть в диапазоне [0; 1]");
        efficiency_ = e;
    }

    double cost() const override { return 150.0 * movingParts_; }
    std::string type() const override { return "Механизм"; }
    void print(std::ostream& os) const override {
        os << type() << " '" << getName() << "', масса=" << getMass() << " кг, ";
        printMech(os);
    }
    virtual void run() const {
        std::cout << "  Механизм '" << getName() << "' работает, КПД=" << efficiency_ * 100 << "%\n";
    }

protected:
    void printMech(std::ostream& os) const {
        os << "подвижных частей=" << movingParts_ << ", КПД=" << efficiency_;
    }
};

class Part : public Mechanism {
private:
    std::string material_;
    double price_;
    int quantity_;

    friend Part operator-(const Part& a, const Part& b);
    friend Part operator*(const Part& a, int k);

    bool checkMaterial(const std::string& m) const {
        if (m.empty()) return false;
        return true;
    }

    bool checkPrice(double p) const {
        if (p < 0 || !std::isfinite(p)) return false;
        return true;
    }

    bool checkQuantity(int q) const {
        if (q < 1) return false;
        return true;
    }

public:

    Part() : Product(), Mechanism("Без названия", 1.0, 0, 1.0), material_("сталь"), price_(10), quantity_(1) {
        std::cout << "  Конструктор (по умолчанию): Деталь №" << getId() << " | Материал: " << material_
            << " | Цена: " << price_ << " | Кол-во: " << quantity_ << "\n";
    }
    Part(const std::string& n, double m, const std::string& mat, double price, int q = 1,
        int moving = 0, double eff = 1.0)
        : Product(n, m), Mechanism(n, m, moving, eff), material_(mat), price_(price), quantity_(q) {
        if (!checkMaterial(material_)) throw std::invalid_argument("Материал не может быть пустым");
        if (!checkPrice(price_)) throw std::invalid_argument("Цена не может быть отрицательной");
        if (!checkQuantity(quantity_)) throw std::invalid_argument("Количество должно быть >= 1");
        std::cout << "  Конструктор (с параметрами): Деталь №" << getId() << " | Материал: " << material_
            << " | Цена: " << price_ << " | Кол-во: " << quantity_ << "\n";
    }
    Part(const Part& o)
        : Product(o), Mechanism(o), material_(o.material_), price_(o.price_), quantity_(o.quantity_) {
        std::cout << "  Конструктор копирования: Деталь №" << getId() << " | Материал: " << material_
            << " | Цена: " << price_ << " | Кол-во: " << quantity_ << "\n";
    }
    Part(Part&& o) noexcept
        : Product(std::move(o)), Mechanism(std::move(o)), material_(std::move(o.material_)),
        price_(o.price_), quantity_(o.quantity_) {
        std::cout << "  Конструктор перемещения: Деталь №" << getId() << " | Материал: " << material_
            << " | Цена: " << price_ << " | Кол-во: " << quantity_ << "\n";
    }
    ~Part() { std::cout << "  Деталь №" << getId() << " удалена\n"; }

    const std::string& getMaterial() const { return material_; }
    double getPrice() const { return price_; }
    int getQuantity() const { return quantity_; }
    void setMaterial(const std::string& m) {
        if (!checkMaterial(m)) throw std::invalid_argument("Материал не может быть пустым");
        material_ = m;
    }
    void setPrice(double p) {
        if (!checkPrice(p)) throw std::invalid_argument("Цена не может быть отрицательной");
        price_ = p;
    }
    void setQuantity(int q) {
        if (!checkQuantity(q)) throw std::invalid_argument("Количество должно быть >= 1");
        quantity_ = q;
    }

    double cost() const override { return price_ * quantity_; }
    std::string type() const override { return "Деталь"; }
    void print(std::ostream& os) const override {
        os << type() << " '" << getName() << "', масса=" << getMass() << " кг, ";
        printPart(os);
        os << "; ";
        printMech(os);
    }
    void run() const override {
        std::cout << "  Деталь '" << getName() << "' работает в составе механизма (подвижных частей: "
            << getMovingParts() << ")\n";
    }

    std::string describe() const { return "Part::describe -> деталь из материала " + material_; }

    Part& operator++() {
        if (quantity_ == std::numeric_limits<int>::max()) throw std::invalid_argument("Количество достигло предела типа int");
        ++quantity_;
        return *this;
    }
    Part operator++(int) { Part t(*this); ++*this; return t; }
    Part& operator--() {
        if (quantity_ <= 1) throw std::invalid_argument("Количество не может стать меньше 1");
        --quantity_;
        return *this;
    }
    Part operator--(int) { Part t(*this); --*this; return t; }

    Part operator+(const Part& r) const {
        return Part(getName() + "+" + r.getName(), getMass() + r.getMass(), material_,
            price_ + r.price_, 1, getMovingParts(), getEfficiency());
    }

protected:
    void printPart(std::ostream& os) const {
        os << "материал=" << material_ << ", цена=" << price_ << ", кол-во=" << quantity_;
    }
};

Part operator-(const Part& a, const Part& b) {
    if (a.getMass() <= b.getMass())
        throw std::invalid_argument("Результат вычитания: масса <= 0");
    return Part(a.getName() + "-" + b.getName(), a.getMass() - b.getMass(), a.material_,
        a.price_, a.quantity_, a.getMovingParts(), a.getEfficiency());
}

Part operator*(const Part& a, int k) {
    if (k < 1) throw std::invalid_argument("Множитель должен быть >= 1");
    long long total = static_cast<long long>(a.quantity_) * k;
    if (total > std::numeric_limits<int>::max())
        throw std::invalid_argument("Количество превышает предел типа int");
    Part r(a);
    r.setQuantity(static_cast<int>(total));
    return r;
}

bool operator==(const Part& a, const Part& b) {
    return a.getName() == b.getName() && a.getMaterial() == b.getMaterial() &&
        a.getMass() == b.getMass();
}

class Worker {
private:
    std::string name_;
    std::string position_;
    int age_;
    double salary_;
    int experience_;

    bool checkName(const std::string& n) const {
        if (n.empty()) return false;
        return true;
    }

    bool checkPosition(const std::string& p) const {
        if (p.empty()) return false;
        return true;
    }

    bool checkAge(int a) const {
        if (a < 16 || a > 80) return false;
        return true;
    }

    bool checkSalary(double s) const {
        if (s <= 0 || s > 1000000 || !std::isfinite(s)) return false;
        return true;
    }

    bool checkExperience(int e, int age) const {
        if (e < 0 || e > age - 16) return false;
        return true;
    }

public:
    Worker(std::string name, std::string position, int age, double salary, int experience)
        : name_(std::move(name)), position_(std::move(position)), age_(age), salary_(salary),
        experience_(experience) {
        if (!checkName(name_)) throw std::invalid_argument("Имя работника не может быть пустым");
        if (!checkPosition(position_)) throw std::invalid_argument("Должность не может быть пустой");
        if (!checkAge(age_)) throw std::invalid_argument("Возраст должен быть в диапазоне [16; 80] лет");
        if (!checkSalary(salary_)) throw std::invalid_argument("Зарплата должна быть в диапазоне (0; 1000000] руб.");
        if (!checkExperience(experience_, age_)) throw std::invalid_argument("Стаж должен быть от 0 до (возраст - 16) лет");
        std::cout << "  Конструктор (с параметрами): Работник | Имя: " << name_ << " | Должность: " << position_
            << " | Возраст: " << age_ << " | Зарплата: " << salary_ << " | Стаж: " << experience_ << "\n";
    }
    const std::string& getName() const { return name_; }
    const std::string& getPosition() const { return position_; }
    int getAge() const { return age_; }
    double getSalary() const { return salary_; }
    int getExperience() const { return experience_; }
};

class Passport {
private:
    std::string serial_;
    int year_;

    bool checkSerial(const std::string& s) const {
        if (s.empty()) return false;
        return true;
    }

    bool checkYear(int y) const {
        if (y < 1900 || y > 2100) return false;
        return true;
    }

public:
    Passport(std::string s = "N/A", int y = 2024) : serial_(std::move(s)), year_(y) {
        if (!checkSerial(serial_)) throw std::invalid_argument("Серийный номер паспорта не может быть пустым");
        if (!checkYear(year_)) throw std::invalid_argument("Год паспорта должен быть в диапазоне [1900; 2100]");
        std::cout << "  Конструктор (с параметрами): Паспорт | Серия: " << serial_ << " | Год: " << year_ << "\n";
    }
    const std::string& getSerial() const { return serial_; }
    int getYear() const { return year_; }
};

class Unit : virtual public Product {
private:
    std::vector<std::shared_ptr<Part>> parts_;
    Passport passport_;
    Worker* worker_ = nullptr;
    std::size_t maxParts_;

    bool checkMaxParts(std::size_t n) const {
        if (n < 1) return false;
        return true;
    }

public:
    Unit() : Product("Узел", 5.0), maxParts_(5) {
        std::cout << "  Конструктор (по умолчанию): Узел №" << getId() << " | Вместимость: " << maxParts_ << "\n";
    }
    Unit(const std::string& n, double m, std::size_t maxParts, const Passport& pass)
        : Product(n, m), passport_(pass), maxParts_(maxParts) {
        if (!checkMaxParts(maxParts_)) throw std::invalid_argument("Вместимость узла должна быть >= 1");
        std::cout << "  Конструктор (с параметрами): Узел №" << getId() << " | Вместимость: " << maxParts_
            << " | Паспорт: " << passport_.getSerial() << "/" << passport_.getYear() << "\n";
    }
    Unit(const Unit& o)
        : Product(o), parts_(o.parts_), passport_(o.passport_), worker_(o.worker_),
        maxParts_(o.maxParts_) {
        std::cout << "  Конструктор копирования: Узел №" << getId() << " | Вместимость: " << maxParts_
            << " | Деталей внутри: " << parts_.size() << "\n";
    }
    Unit(Unit&& o) noexcept
        : Product(std::move(o)), parts_(std::move(o.parts_)), passport_(std::move(o.passport_)),
        worker_(o.worker_), maxParts_(o.maxParts_) {
        o.worker_ = nullptr;
        std::cout << "  Конструктор перемещения: Узел №" << getId() << " | Вместимость: " << maxParts_
            << " | Деталей внутри: " << parts_.size() << "\n";
    }
    ~Unit() { std::cout << "  Узел №" << getId() << " удалён\n"; }

    void addPart(std::shared_ptr<Part> p) {
        if (!p) throw std::invalid_argument("Пустой указатель на деталь");
        if (parts_.size() >= maxParts_) throw std::runtime_error("Узел заполнен, больше деталей нет места");
        parts_.push_back(std::move(p));
    }
    void removePart(const std::string& name) {
        for (auto it = parts_.begin(); it != parts_.end(); ++it) {
            if ((*it)->getName() == name) {
                parts_.erase(it);
                return;
            }
        }
        throw std::runtime_error("Деталь '" + name + "' не найдена в узле");
    }
    std::size_t partsCount() const { return parts_.size(); }
    std::size_t getMaxParts() const { return maxParts_; }
    const std::vector<std::shared_ptr<Part>>& getParts() const { return parts_; }
    void assignWorker(Worker* w) { worker_ = w; }
    const Worker* getWorker() const { return worker_; }
    const Passport& getPassport() const { return passport_; }

    void certify(const Inspector& ins) const;

    double cost() const override {
        double sum = 50.0;
        for (const auto& p : parts_) sum += p->cost();
        return sum;
    }
    std::string type() const override { return "Узел"; }
    void print(std::ostream& os) const override {
        os << type() << " '" << getName() << "', масса=" << getMass() << " кг, ";
        printUnit(os);
    }

    std::string describe() const { return "Unit::describe -> узел, деталей внутри: " + std::to_string(parts_.size()); }

protected:
    void printUnit(std::ostream& os) const {
        os << "паспорт=" << passport_.getSerial() << "/" << passport_.getYear()
            << ", деталей внутри=" << parts_.size();
        if (worker_) os << ", ответственный=" << worker_->getName();
    }
};

void Unit::certify(const Inspector& ins) const { ins.check(*this); }

class Gearbox : public Unit, public Mechanism {
private:
    double ratio_;

    bool checkRatio(double r) const {
        if (r <= 0 || !std::isfinite(r)) return false;
        return true;
    }

public:
    Gearbox() : Product("Редуктор", 20.0), Unit(), Mechanism(), ratio_(2.0) {
        std::cout << "  Конструктор (по умолчанию): Редуктор №" << getId() << " | Передаточное число: " << ratio_ << "\n";
    }

    Gearbox(const std::string& n, double m, std::size_t maxParts, const Passport& pass,
        int moving, double eff, double ratio)
        : Product(n, m), Unit(n, m, maxParts, pass), Mechanism(n, m, moving, eff), ratio_(ratio) {
        if (!checkRatio(ratio_)) throw std::invalid_argument("Передаточное число должно быть > 0");
        std::cout << "  Конструктор (с параметрами): Редуктор №" << getId() << " | Передаточное число: " << ratio_ << "\n";
    }

    Gearbox(const std::string& n, const Unit& u, const Mechanism& m, double ratio)
        : Product(n, u.getMass() + m.getMass()), Unit(u), Mechanism(m), ratio_(ratio) {
        if (!checkRatio(ratio_)) throw std::invalid_argument("Передаточное число должно быть > 0");
        std::cout << "  Конструктор (из узла и механизма): Редуктор №" << getId() << " | Узел: " << u.getName()
            << " | Механизм: " << m.getName() << " | Передаточное число: " << ratio_ << "\n";
    }
    Gearbox(const Gearbox& o)
        : Product(o), Unit(o), Mechanism(o), ratio_(o.ratio_) {
        std::cout << "  Конструктор копирования: Редуктор №" << getId() << " | Передаточное число: " << ratio_ << "\n";
    }
    Gearbox(Gearbox&& o) noexcept
        : Product(std::move(o)), Unit(std::move(o)), Mechanism(std::move(o)), ratio_(o.ratio_) {
        std::cout << "  Конструктор перемещения: Редуктор №" << getId() << " | Передаточное число: " << ratio_ << "\n";
    }
    ~Gearbox() { std::cout << "  Редуктор №" << getId() << " удалён\n"; }

    double getRatio() const { return ratio_; }
    void setRatio(double r) {
        if (!checkRatio(r)) throw std::invalid_argument("Передаточное число должно быть > 0");
        ratio_ = r;
    }

    double cost() const override { return Unit::cost() + Mechanism::cost() + 100.0 * ratio_; }
    std::string type() const override { return "Редуктор"; }
    void print(std::ostream& os) const override {
        os << type() << " '" << getName() << "', масса=" << getMass() << " кг, ";
        printUnit(os);
        os << "; ";
        printMech(os);
        os << "; передаточное число=" << ratio_;
    }
    void run() const override {
        Mechanism::run();
        std::cout << "  (передаточное число " << ratio_ << ", деталей внутри " << partsCount() << ")\n";
    }
};

namespace io {

    std::string trim(const std::string& s) {
        const char* ws = " \t\r\n\v\f";
        std::size_t b = s.find_first_not_of(ws);
        if (b == std::string::npos) return "";
        std::size_t e = s.find_last_not_of(ws);
        return s.substr(b, e - b + 1);
    }

    std::string readLine(const std::string& prompt) {
        std::cout << prompt;
        std::string line;
        if (!std::getline(std::cin, line)) throw std::ios_base::failure("Ввод завершён (конец потока)");
        return trim(line);
    }

    long long readInteger(const std::string& prompt, long long lo, long long hi, const std::string& rangeHint) {
        while (true) {
            std::string s = readLine(prompt);
            try {
                if (s.empty()) throw std::invalid_argument("пусто");
                std::size_t pos = 0;
                long long v = std::stoll(s, &pos);
                if (pos != s.size()) throw std::invalid_argument("лишние символы");
                if (v < lo || v > hi) throw std::out_of_range("диапазон");
                return v;
            }
            catch (const std::invalid_argument&) {
                std::cout << "  Ошибка ввода: нужно целое число (без букв, пробелов внутри и дробной части). Повторите.\n";
            }
            catch (const std::out_of_range&) {
                std::cout << "  Ошибка ввода: значение вне допустимого диапазона (" << rangeHint << "). Повторите.\n";
            }
        }
    }

    int readInt(const std::string& prompt) {
        return static_cast<int>(readInteger(prompt, std::numeric_limits<int>::min(), std::numeric_limits<int>::max(),
            "тип int: от " + std::to_string(std::numeric_limits<int>::min()) + " до " + std::to_string(std::numeric_limits<int>::max())));
    }

    std::size_t readSize(const std::string& prompt) {
        return static_cast<std::size_t>(readInteger(prompt, 0, std::numeric_limits<long long>::max(),
            "беззнаковый тип size_t: значение не может быть отрицательным"));
    }

    int readChoice(const std::string& prompt, int lo, int hi) {
        return static_cast<int>(readInteger(prompt, lo, hi,
            "допустимо от " + std::to_string(lo) + " до " + std::to_string(hi)));
    }

    double readDouble(const std::string& prompt) {
        while (true) {
            std::string s = readLine(prompt);
            try {
                if (s.empty()) throw std::invalid_argument("пусто");
                std::size_t pos = 0;
                double v = std::stod(s, &pos);
                if (pos != s.size()) throw std::invalid_argument("лишние символы");
                if (!std::isfinite(v)) throw std::invalid_argument("не конечное число");
                return v;
            }
            catch (const std::invalid_argument&) {
                std::cout << "  Ошибка ввода: нужно вещественное число (дробная часть через точку, например 3.14). Повторите.\n";
            }
            catch (const std::out_of_range&) {
                std::cout << "  Ошибка ввода: число выходит за пределы типа double. Повторите.\n";
            }
        }
    }

    int menu(const std::string& title, const std::vector<std::string>& items, const std::string& zero = "Назад") {
        std::cout << "\n--- " << title << " ---\n";
        for (std::size_t i = 0; i < items.size(); ++i) std::cout << "  " << (i + 1) << ". " << items[i] << "\n";
        std::cout << "  0. " << zero << "\n";
        return readChoice("Ваш выбор: ", 0, static_cast<int>(items.size()));
    }

    template <class F>
    void guarded(F&& action) {
        try {
            action();
        }
        catch (const std::ios_base::failure&) { throw; }
        catch (const std::invalid_argument& e) { std::cout << "  [Ошибка данных] " << e.what() << "\n"; }
        catch (const std::runtime_error& e) { std::cout << "  [Ошибка операции] " << e.what() << "\n"; }
        catch (const std::exception& e) { std::cout << "  [Системная ошибка] " << e.what() << "\n"; }
    }

}

struct Storage {
    std::vector<std::shared_ptr<Part>> parts;
    std::vector<std::shared_ptr<Mechanism>> mechanisms;
    std::vector<std::shared_ptr<Unit>> units;
    std::vector<std::shared_ptr<Gearbox>> gearboxes;
    std::vector<std::shared_ptr<Product>> poly;
    std::vector<std::shared_ptr<Worker>> workers;
};

template <class T>
void printList(const std::vector<std::shared_ptr<T>>& v) {
    if (v.empty()) { std::cout << "  (список пуст)\n"; return; }
    for (std::size_t i = 0; i < v.size(); ++i) std::cout << "  " << (i + 1) << ". " << *v[i] << "\n";
}

template <class T>
std::shared_ptr<T> selectObject(const std::vector<std::shared_ptr<T>>& v, const std::string& what) {
    if (v.empty()) throw std::runtime_error("Нет ни одного объекта (" + what + "). Сначала создайте его");
    printList(v);
    int idx = io::readChoice("Номер объекта (" + what + "), 0 — отмена: ", 0, static_cast<int>(v.size()));
    if (idx == 0) return nullptr;
    return v[static_cast<std::size_t>(idx - 1)];
}

std::shared_ptr<Worker> selectWorker(const Storage& st) {
    if (st.workers.empty()) throw std::runtime_error("Нет ни одного работника. Сначала создайте его");
    for (std::size_t i = 0; i < st.workers.size(); ++i) std::cout << "  " << (i + 1) << ". " << st.workers[i]->getName() << " — " << st.workers[i]->getPosition() << "\n";
    int idx = io::readChoice("Номер работника, 0 — отмена: ", 0, static_cast<int>(st.workers.size()));
    if (idx == 0) return nullptr;
    return st.workers[static_cast<std::size_t>(idx - 1)];
}

template <class T, class InputFn>
void createObject(int kind, std::vector<std::shared_ptr<T>>& v, const std::string& what, InputFn inputParams) {
    std::shared_ptr<T> obj;
    switch (kind) {
    case 1: obj = std::make_shared<T>(); break;
    case 2: obj = inputParams(); break;
    case 3: {
        auto src = selectObject(v, what);
        if (src) obj = std::make_shared<T>(*src);
        break;
    }
    case 4: {
        auto src = selectObject(v, what);
        if (src) {
            obj = std::make_shared<T>(std::move(*src));
            std::cout << "  Исходный объект после перемещения остался в «пустом» состоянии (moved-from)\n";
        }
        break;
    }
    default: break;
    }
    if (obj) {
        v.push_back(obj);
        std::cout << "  Создан объект, его номер в списке: " << v.size() << "\n";
    }
}

std::shared_ptr<Part> inputPart() {
    std::string name = io::readLine("Название: ");
    double mass = io::readDouble("Масса, кг: ");
    std::string material = io::readLine("Материал: ");
    double price = io::readDouble("Цена: ");
    int q = io::readInt("Количество: ");
    return std::make_shared<Part>(name, mass, material, price, q);
}

std::shared_ptr<Mechanism> inputMechanism() {
    std::string name = io::readLine("Название: ");
    double mass = io::readDouble("Масса, кг: ");
    int moving = io::readInt("Число подвижных частей: ");
    double eff = io::readDouble("КПД (от 0 до 1): ");
    return std::make_shared<Mechanism>(name, mass, moving, eff);
}

std::shared_ptr<Unit> inputUnit() {
    std::string name = io::readLine("Название: ");
    double mass = io::readDouble("Масса, кг: ");
    std::size_t maxParts = io::readSize("Вместимость (макс. число деталей): ");
    std::string serial = io::readLine("Серийный номер паспорта: ");
    int year = io::readInt("Год паспорта: ");
    return std::make_shared<Unit>(name, mass, maxParts, Passport(serial, year));
}

std::shared_ptr<Gearbox> inputGearbox() {
    std::string name = io::readLine("Название: ");
    double mass = io::readDouble("Масса, кг: ");
    std::size_t maxParts = io::readSize("Вместимость (макс. число деталей): ");
    std::string serial = io::readLine("Серийный номер паспорта: ");
    int year = io::readInt("Год паспорта: ");
    int moving = io::readInt("Число подвижных частей: ");
    double eff = io::readDouble("КПД (от 0 до 1): ");
    double ratio = io::readDouble("Передаточное число: ");
    return std::make_shared<Gearbox>(name, mass, maxParts, Passport(serial, year), moving, eff, ratio);
}

void productOperations(Product& p) {
    while (true) {
        int c = io::menu("Product: «" + p.getName() + "»", {
            "operator<< (вывод, позднее связывание через print)",
            "Геттеры: getName, getMass, getId",
            "setName",
            "setMass",
            "cost() и type() (виртуальные, позднее связывание)",
            "describe() (не виртуальная, раннее связывание)",
            "Inspector::check (дружественный класс)" });
        if (c == 0) return;
        io::guarded([&] {
            switch (c) {
            case 1: std::cout << "  " << p << "\n"; break;
            case 2:
                std::cout << "  Название: " << p.getName() << " | Масса: " << p.getMass() << " кг | №" << p.getId() << "\n";
                break;
            case 3:
                p.setName(io::readLine("Новое название: "));
                std::cout << "  Готово\n";
                break;
            case 4:
                p.setMass(io::readDouble("Новая масса, кг: "));
                std::cout << "  Готово\n";
                break;
            case 5:
                std::cout << "  type() = " << p.type() << ", cost() = " << p.cost() << "\n";
                break;
            case 6:
                std::cout << "  " << p.describe() << "\n";
                break;
            case 7: {
                Inspector ins;
                ins.check(p);
                break;
            }
            }
            });
    }
}

void partOperations(Part& p) {
    while (true) {
        int c = io::menu("Part: «" + p.getName() + "»", {
            "Геттеры: getMaterial, getPrice, getQuantity",
            "setMaterial",
            "setPrice",
            "setQuantity",
            "++деталь (префиксный инкремент)",
            "деталь++ (постфиксный инкремент)",
            "--деталь (префиксный декремент)",
            "деталь-- (постфиксный декремент)",
            "describe() (Part::describe и Product::describe)" });
        if (c == 0) return;
        io::guarded([&] {
            switch (c) {
            case 1:
                std::cout << "  Материал: " << p.getMaterial() << " | Цена: " << p.getPrice()
                    << " | Количество: " << p.getQuantity() << "\n";
                break;
            case 2: p.setMaterial(io::readLine("Новый материал: ")); std::cout << "  Готово\n"; break;
            case 3: p.setPrice(io::readDouble("Новая цена: ")); std::cout << "  Готово\n"; break;
            case 4: p.setQuantity(io::readInt("Новое количество: ")); std::cout << "  Готово\n"; break;
            case 5: ++p; std::cout << "  После ++: кол-во = " << p.getQuantity() << "\n"; break;
            case 6: {
                Part old = p++;
                std::cout << "  Было: " << old.getQuantity() << ", стало: " << p.getQuantity() << "\n";
                break;
            }
            case 7: --p; std::cout << "  После --: кол-во = " << p.getQuantity() << "\n"; break;
            case 8: {
                Part old = p--;
                std::cout << "  Было: " << old.getQuantity() << ", стало: " << p.getQuantity() << "\n";
                break;
            }
            case 9:
                std::cout << "  " << p.describe() << "\n";
                std::cout << "  " << p.Product::describe() << "\n";
                break;
            }
            });
    }
}

void partPairOperations(Storage& st) {
    std::cout << "Выберите первую деталь:\n";
    auto a = selectObject(st.parts, "деталь A");
    if (!a) return;
    std::cout << "Выберите вторую деталь:\n";
    auto b = selectObject(st.parts, "деталь B");
    if (!b) return;
    while (true) {
        int c = io::menu("Операции над A и B", {
            "A + B (метод класса)",
            "A - B (дружественная функция)",
            "A * k (дружественная функция)",
            "A == B (обычная функция)",
            "compareMass(A, B) (дружественная функция)" });
        if (c == 0) return;
        io::guarded([&] {
            switch (c) {
            case 1: { Part r = *a + *b; std::cout << "  A + B: " << r << "\n"; break; }
            case 2: { Part r = *a - *b; std::cout << "  A - B: " << r << "\n"; break; }
            case 3: {
                int k = io::readInt("Множитель k: ");
                Part r = *a * k;
                std::cout << "  A * " << k << ": " << r << "\n";
                break;
            }
            case 4: std::cout << "  A == B : " << std::boolalpha << (*a == *b) << "\n"; break;
            case 5: compareMass(*a, *b); break;
            }
            });
    }
}

void mechanismOperations(Mechanism& m);

void partMenu(Storage& st) {
    while (true) {
        int c = io::menu("ДЕТАЛЬ (Part)", {
            "Конструктор по умолчанию",
            "Конструктор с параметрами",
            "Конструктор копирования",
            "Конструктор перемещения",
            "Показать все детали",
            "Общие операции Product",
            "Операции Part (материал, цена, количество, ++ / --)",
            "Операции над двумя деталями (+, -, *, ==, compareMass)",
            "Ввод через operator>> («Название Масса»)",
            "Операции Mechanism (унаследовано: подвижные части, КПД, run)" });
        if (c == 0) return;
        io::guarded([&] {
            if (c <= 4) { createObject(c, st.parts, "деталь", inputPart); return; }
            if (c == 5) { printList(st.parts); return; }
            if (c == 8) { partPairOperations(st); return; }
            auto p = selectObject(st.parts, "деталь");
            if (!p) return;
            if (c == 6) productOperations(*p);
            else if (c == 7) partOperations(*p);
            else if (c == 10) mechanismOperations(*p);
            else if (c == 9) {
                std::istringstream in(io::readLine("Введите «Название Масса» (название — одно слово): "));
                in >> *p;
                if (in.fail()) throw std::invalid_argument("Неверный формат: ожидалось «слово число»");
                std::string rest;
                if (in >> rest) throw std::invalid_argument("После массы обнаружены лишние символы");
                std::cout << "  " << *p << "\n";
            }
            });
    }
}

void mechanismOperations(Mechanism& m) {
    while (true) {
        int c = io::menu("Mechanism: «" + m.getName() + "»", {
            "Геттеры: getMovingParts, getEfficiency",
            "setMovingParts",
            "setEfficiency",
            "run() (виртуальная)" });
        if (c == 0) return;
        io::guarded([&] {
            switch (c) {
            case 1:
                std::cout << "  Подвижных частей: " << m.getMovingParts() << " | КПД: " << m.getEfficiency() << "\n";
                break;
            case 2: m.setMovingParts(io::readInt("Новое число подвижных частей: ")); std::cout << "  Готово\n"; break;
            case 3: m.setEfficiency(io::readDouble("Новый КПД (от 0 до 1): ")); std::cout << "  Готово\n"; break;
            case 4: m.run(); break;
            }
            });
    }
}

void mechanismMenu(Storage& st) {
    while (true) {
        int c = io::menu("МЕХАНИЗМ (Mechanism)", {
            "Конструктор по умолчанию",
            "Конструктор с параметрами",
            "Конструктор копирования",
            "Конструктор перемещения",
            "Показать все механизмы",
            "Общие операции Product",
            "Операции Mechanism" });
        if (c == 0) return;
        io::guarded([&] {
            if (c <= 4) { createObject(c, st.mechanisms, "механизм", inputMechanism); return; }
            if (c == 5) { printList(st.mechanisms); return; }
            auto m = selectObject(st.mechanisms, "механизм");
            if (!m) return;
            if (c == 6) productOperations(*m);
            else if (c == 7) mechanismOperations(*m);
            });
    }
}

std::shared_ptr<Worker> inputWorker() {
    std::string name = io::readLine("Имя: ");
    std::string position = io::readLine("Должность: ");
    int age = io::readInt("Возраст, лет: ");
    double salary = io::readDouble("Зарплата, руб./мес.: ");
    int experience = io::readInt("Стаж, лет: ");
    return std::make_shared<Worker>(name, position, age, salary, experience);
}

void printWorkersTable(const std::vector<std::shared_ptr<Worker>>& workers) {
    if (workers.empty()) { std::cout << "  (список пуст)\n"; return; }

    const std::vector<std::string> head = { "№", "Имя", "Должность", "Возраст", "Зарплата, руб.", "Стаж, лет" };
    std::vector<std::vector<std::string>> rows;
    for (std::size_t i = 0; i < workers.size(); ++i) {
        std::ostringstream salary;
        salary << std::fixed << std::setprecision(2) << workers[i]->getSalary();
        rows.push_back({ std::to_string(i + 1), workers[i]->getName(), workers[i]->getPosition(),
            std::to_string(workers[i]->getAge()), salary.str(), std::to_string(workers[i]->getExperience()) });
    }

    std::vector<std::size_t> width;
    for (const auto& h : head) width.push_back(h.size());
    for (const auto& r : rows)
        for (std::size_t j = 0; j < r.size(); ++j)
            if (r[j].size() > width[j]) width[j] = r[j].size();

    auto line = [&] {
        std::cout << "  +";
        for (std::size_t w : width) std::cout << std::string(w + 2, '-') << "+";
        std::cout << "\n";
        };

    auto printRow = [&](const std::vector<std::string>& r) {
        std::cout << "  |";
        for (std::size_t j = 0; j < r.size(); ++j) {
            std::cout << " " << ((j == 1 || j == 2) ? std::left : std::right)
                << std::setw(static_cast<int>(width[j])) << r[j] << " |";
        }
        std::cout << "\n";
        };

    line();
    printRow(head);
    line();
    for (const auto& r : rows) printRow(r);
    line();
}

std::string sortKey(std::string s) {
    for (char& ch : s) {
        unsigned char c = static_cast<unsigned char>(ch);
        if (c >= 'A' && c <= 'Z') c += 32;
        else if (c >= 0xC0 && c <= 0xDF) c += 32;
        else if (c == 0xA8) c = 0xB8;
        ch = static_cast<char>(c);
    }
    return s;
}

void sortWorkers(std::vector<std::shared_ptr<Worker>>& workers, int field, bool ascending) {
    auto less = [field](const std::shared_ptr<Worker>& a, const std::shared_ptr<Worker>& b) {
        switch (field) {
        case 1: return sortKey(a->getName()) < sortKey(b->getName());
        case 2: return sortKey(a->getPosition()) < sortKey(b->getPosition());
        case 3: return a->getAge() < b->getAge();
        case 4: return a->getSalary() < b->getSalary();
        default: return a->getExperience() < b->getExperience();
        }
        };
    if (ascending)
        std::stable_sort(workers.begin(), workers.end(), less);
    else
        std::stable_sort(workers.begin(), workers.end(),
            [&](const std::shared_ptr<Worker>& a, const std::shared_ptr<Worker>& b) { return less(b, a); });
}

void workerMenu(Storage& st) {
    while (true) {
        int c = io::menu("РАБОТНИКИ (Worker)", {
            "Создать работника",
            "Показать таблицу работников",
            "Сортировать таблицу" });
        if (c == 0) return;
        io::guarded([&] {
            if (c == 1) {
                st.workers.push_back(inputWorker());
                std::cout << "  Создан работник №" << st.workers.size() << "\n";
            }
            else if (c == 2) {
                printWorkersTable(st.workers);
            }
            else {
                if (st.workers.empty()) throw std::runtime_error("Нет ни одного работника. Сначала создайте его");
                int field = io::menu("Сортировать по", { "Имени", "Должности", "Возрасту", "Зарплате", "Стажу" });
                if (field == 0) return;
                int order = io::menu("Порядок сортировки", { "По возрастанию", "По убыванию" });
                if (order == 0) return;
                sortWorkers(st.workers, field, order == 1);
                printWorkersTable(st.workers);
            }
            });
    }
}

void unitOperations(Unit& u, Storage& st) {
    while (true) {
        int c = io::menu("Unit: «" + u.getName() + "»", {
            "Геттеры: вместимость, число деталей, паспорт, ответственный, список деталей",
            "addPart: добавить существующую деталь",
            "addPart(nullptr): проверка исключения",
            "removePart: удалить деталь по названию",
            "assignWorker: назначить ответственного",
            "assignWorker(nullptr): снять ответственного",
            "certify: проверка Inspector",
            "describe() (Unit::describe, раннее связывание)" });
        if (c == 0) return;
        io::guarded([&] {
            switch (c) {
            case 1:
                std::cout << "  Вместимость: " << u.getMaxParts() << " | Деталей внутри: " << u.partsCount()
                    << " | Паспорт: " << u.getPassport().getSerial() << "/" << u.getPassport().getYear()
                    << " | Ответственный: " << (u.getWorker() ? u.getWorker()->getName() : std::string("не назначен")) << "\n";
                for (const auto& p : u.getParts()) std::cout << "    - " << *p << "\n";
                break;
            case 2: {
                auto p = selectObject(st.parts, "деталь");
                if (p) { u.addPart(p); std::cout << "  Деталь добавлена\n"; }
                break;
            }
            case 3: u.addPart(nullptr); break;
            case 4:
                u.removePart(io::readLine("Название удаляемой детали: "));
                std::cout << "  Деталь удалена из узла\n";
                break;
            case 5: {
                auto w = selectWorker(st);
                if (w) { u.assignWorker(w.get()); std::cout << "  Ответственный назначен\n"; }
                break;
            }
            case 6: u.assignWorker(nullptr); std::cout << "  Ответственный снят\n"; break;
            case 7: { Inspector ins; u.certify(ins); break; }
            case 8: std::cout << "  " << u.describe() << "\n"; break;
            }
            });
    }
}

void unitMenu(Storage& st) {
    while (true) {
        int c = io::menu("УЗЕЛ (Unit)", {
            "Конструктор по умолчанию",
            "Конструктор с параметрами",
            "Конструктор копирования",
            "Конструктор перемещения",
            "Показать все узлы",
            "Общие операции Product",
            "Операции Unit (детали, ответственный, Inspector)" });
        if (c == 0) return;
        io::guarded([&] {
            if (c <= 4) { createObject(c, st.units, "узел", inputUnit); return; }
            if (c == 5) { printList(st.units); return; }
            auto u = selectObject(st.units, "узел");
            if (!u) return;
            if (c == 6) productOperations(*u);
            else if (c == 7) unitOperations(*u, st);
            });
    }
}

void gearboxOperations(Gearbox& g) {
    while (true) {
        int c = io::menu("Gearbox: «" + g.getName() + "»", {
            "getRatio",
            "setRatio",
            "Стоимость: Unit::cost, Mechanism::cost и итоговая cost()",
            "describe() (Unit::describe через доминирование)" });
        if (c == 0) return;
        io::guarded([&] {
            switch (c) {
            case 1: std::cout << "  Передаточное число: " << g.getRatio() << "\n"; break;
            case 2: g.setRatio(io::readDouble("Новое передаточное число: ")); std::cout << "  Готово\n"; break;
            case 3:
                std::cout << "  Unit::cost() = " << g.Unit::cost() << ", Mechanism::cost() = " << g.Mechanism::cost()
                    << ", Gearbox::cost() = " << g.cost() << "\n";
                break;
            case 4: std::cout << "  " << g.describe() << "\n"; break;
            }
            });
    }
}

void gearboxMenu(Storage& st) {
    while (true) {
        int c = io::menu("РЕДУКТОР (Gearbox = Unit + Mechanism)", {
            "Конструктор по умолчанию",
            "Конструктор с параметрами",
            "Конструктор копирования",
            "Конструктор перемещения",
            "Создать из существующих узла и механизма",
            "Показать все редукторы",
            "Общие операции Product",
            "Операции Unit (детали, ответственный, Inspector)",
            "Операции Mechanism (части, КПД, run)",
            "Операции Gearbox (передаточное число, стоимость)" });
        if (c == 0) return;
        io::guarded([&] {
            if (c <= 4) { createObject(c, st.gearboxes, "редуктор", inputGearbox); return; }
            if (c == 5) {
                std::cout << "Выберите узел:\n";
                auto u = selectObject(st.units, "узел");
                if (!u) return;
                std::cout << "Выберите механизм:\n";
                auto m = selectObject(st.mechanisms, "механизм");
                if (!m) return;
                std::string name = io::readLine("Название редуктора: ");
                double ratio = io::readDouble("Передаточное число: ");
                auto g = std::make_shared<Gearbox>(name, *u, *m, ratio);
                st.gearboxes.push_back(g);
                std::cout << "  Создан редуктор из узла «" << u->getName() << "» и механизма «" << m->getName()
                    << "», его номер в списке: " << st.gearboxes.size() << "\n";
                return;
            }
            if (c == 6) { printList(st.gearboxes); return; }
            auto g = selectObject(st.gearboxes, "редуктор");
            if (!g) return;
            if (c == 7) productOperations(*g);
            else if (c == 8) unitOperations(*g, st);
            else if (c == 9) mechanismOperations(*g);
            else if (c == 10) gearboxOperations(*g);
            });
    }
}

template <class T>
void addToPoly(Storage& st, const std::vector<std::shared_ptr<T>>& v, const std::string& what) {
    auto obj = selectObject(v, what);
    if (obj) {
        st.poly.push_back(obj);
        std::cout << "  Добавлено в контейнер, его размер: " << st.poly.size() << "\n";
    }
}

void polyMenu(Storage& st) {
    while (true) {
        int c = io::menu("ПОЛИМОРФИЗМ И СВЯЗЫВАНИЕ", {
            "Добавить в контейнер деталь",
            "Добавить в контейнер механизм",
            "Добавить в контейнер узел",
            "Добавить в контейнер редуктор",
            "Показать контейнер (позднее связывание: print, type, cost)",
            "compareMass для двух элементов контейнера",
            "Раннее и позднее связывание на примере редуктора",
            "Очистить контейнер (объекты остаются в своих списках)" });
        if (c == 0) return;
        io::guarded([&] {
            switch (c) {
            case 1: addToPoly(st, st.parts, "деталь"); break;
            case 2: addToPoly(st, st.mechanisms, "механизм"); break;
            case 3: addToPoly(st, st.units, "узел"); break;
            case 4: addToPoly(st, st.gearboxes, "редуктор"); break;
            case 5:
                if (st.poly.empty()) std::cout << "  (контейнер пуст)\n";
                for (std::size_t i = 0; i < st.poly.size(); ++i)
                    std::cout << "  " << (i + 1) << ". " << *st.poly[i] << "\n     -> тип: " << st.poly[i]->type()
                    << ", стоимость " << st.poly[i]->cost() << "\n";
                break;
            case 6: {
                if (st.poly.size() < 2) throw std::runtime_error("Для сравнения нужно минимум 2 элемента в контейнере");
                int n = static_cast<int>(st.poly.size());
                int i = io::readChoice("Номер первого элемента: ", 1, n);
                int j = io::readChoice("Номер второго элемента: ", 1, n);
                compareMass(*st.poly[static_cast<std::size_t>(i - 1)], *st.poly[static_cast<std::size_t>(j - 1)]);
                break;
            }
            case 7: {
                auto g = selectObject(st.gearboxes, "редуктор");
                if (!g) break;
                Product* pp = g.get();
                Unit* pu = g.get();
                Mechanism* pm = g.get();
                std::cout << "  " << pp->describe() << "\n";
                std::cout << "  " << pu->describe() << "\n";
                std::cout << "  Позднее: pp->type() = " << pp->type() << ", pp->cost() = " << pp->cost() << "\n";
                std::cout << "  Позднее: pm->type() = " << pm->type() << ", pm->cost() = " << pm->cost() << "\n";
                pm->run();
                break;
            }
            case 8: st.poly.clear(); std::cout << "  Контейнер очищен\n"; break;
            }
            });
    }
}

void runAutoDemo() {
    std::cout << "=== 1. Конструкторы (Part) ===\n";
    Part p1;
    Part p2("Вал", 12.5, "сталь", 300.0, 2);
    Part p3(p2);
    Part p4(std::move(p3));
    std::cout << p2 << "\n";

    std::cout << "\n=== 2. Перегрузка операторов ===\n";
    Part gear("Шестерня", 4.0, "латунь", 120.0);
    Part sum = p2 + gear;
    std::cout << "p2 + gear   : " << sum << "\n";
    Part diff = p2 - gear;
    std::cout << "p2 - gear   : " << diff << "\n";
    Part batch = gear * 5;
    std::cout << "gear * 5    : " << batch << "\n";
    ++gear;
    gear++;
    std::cout << "после ++ ++ : кол-во = " << gear.getQuantity() << "\n";
    --gear;
    std::cout << "после --    : кол-во = " << gear.getQuantity() << "\n";
    std::cout << "gear == p2  : " << std::boolalpha << (gear == p2) << "\n";
    compareMass(p2, gear);

    std::cout << "\n=== 3. Ввод через operator>> ===\n";
    std::istringstream in("Болт 0.05");
    Part bolt("tmp", 1.0, "сталь", 2.0);
    in >> bolt;
    std::cout << bolt << "\n";

    std::cout << "\n=== 4. Одиночное наследование: Узел ===\n";
    Unit unit("Блок питания", 8.0, 3, Passport("BP-001", 2025));
    unit.addPart(std::make_shared<Part>("Плата", 0.3, "текстолит", 80.0));
    std::cout << unit << "\n";
    std::cout << "Стоимость узла: " << unit.cost() << "\n";

    std::cout << "\n=== 5. Множественное наследование: Редуктор (Узел + Механизм) ===\n";
    Gearbox g("Редуктор", 40.0, 2, Passport("RD-001", 2025), 6, 0.92, 3.5);
    Worker w("Иванов И.И.", "Сборщик", 35, 85000.0, 12);
    g.assignWorker(&w);
    g.addPart(std::make_shared<Part>("Шестерня-2", 3.0, "сталь", 150.0));
    g.addPart(std::make_shared<Part>(p2));
    std::cout << g << "\n";
    std::cout << "Общая стоимость редуктора: " << g.cost() << "\n";

    std::cout << "g.getName() = " << g.getName() << ", g.getMass() = " << g.getMass() << "\n";
    g.run();
    Inspector ins;
    g.certify(ins);

    std::cout << "\n=== 6. Копирование и перемещение редуктора ===\n";
    Gearbox g2(g);
    Gearbox g3(std::move(g2));
    std::cout << g3 << "\n";
    Mechanism mech("Привод", 3.0, 2, 0.85);
    Gearbox g4("Редуктор-сборный", unit, mech, 2.5);
    std::cout << g4 << "\n";

    std::cout << "\n=== 7. Раннее и позднее связывание ===\n";
    Product* pp = &g;
    Unit* pu = &g;
    Mechanism* pm = &g;
    std::cout << pp->describe() << "\n";
    std::cout << pu->describe() << "\n";
    std::cout << "Позднее: pp->type() = " << pp->type() << ", pp->cost() = " << pp->cost() << "\n";
    std::cout << "Позднее: pm->type() = " << pm->type() << ", pm->cost() = " << pm->cost() << "\n";
    Mechanism* pmp = &p2;
    std::cout << "Позднее: деталь через Mechanism*: type() = " << pmp->type() << ", cost() = " << pmp->cost() << "\n";
    pmp->run();

    std::cout << "\n=== 8. Полиморфный контейнер ===\n";
    std::vector<std::unique_ptr<Product>> items;
    items.push_back(std::make_unique<Part>("Гайка", 0.02, "сталь", 1.5, 100));
    items.push_back(std::make_unique<Mechanism>("Рычаг", 2.0, 3, 0.8));
    items.push_back(std::make_unique<Unit>("Узел-А", 10.0, 3, Passport("A-77", 2026)));
    items.push_back(std::make_unique<Gearbox>("Редуктор-Б", 25.0, 2, Passport("B-12", 2026), 4, 0.9, 2.0));
    for (const auto& it : items) std::cout << *it << "\n   -> стоимость " << it->cost() << "\n";
    items.clear();

    std::cout << "\n=== 9. Исключительные ситуации ===\n";
    try {
        Part bad("", 5.0, "сталь", 10.0);
    }
    catch (const std::invalid_argument& e) {
        std::cout << "  Ошибка данных: " << e.what() << "\n";
    }
    try {
        g.addPart(std::make_shared<Part>("Лишняя", 1.0, "сталь", 1.0));
    }
    catch (const std::runtime_error& e) {
        std::cout << "  Переполнение: " << e.what() << "\n";
    }
    try {
        g.removePart("Несуществующая");
    }
    catch (const std::runtime_error& e) {
        std::cout << "  Не найдено: " << e.what() << "\n";
    }
    try {
        Part r = gear - p2;
    }
    catch (const std::invalid_argument& e) {
        std::cout << "  Ошибка данных: " << e.what() << "\n";
    }
    try {
        g.setRatio(-1);
    }
    catch (const std::invalid_argument& e) {
        std::cout << "  Ошибка данных: " << e.what() << "\n";
    }

    std::cout << "\n=== Конец демонстрации (вызовутся деструкторы) ===\n";
}

int main() {
#ifdef _WIN32
    SetConsoleOutputCP(1251);
    SetConsoleCP(1251);
#endif

    Storage st;
    try {
        while (true) {
            int c = io::menu("ГЛАВНОЕ МЕНЮ (ЛР №9)", {
                "Деталь (Part)",
                "Механизм (Mechanism)",
                "Узел (Unit)",
                "Редуктор (Gearbox)",
                "Работники (Worker)",
                "Полиморфизм и связывание",
                "Автоматическая демонстрация (исходный сценарий)" }, "Выход");
            if (c == 0) break;
            io::guarded([&] {
                switch (c) {
                case 1: partMenu(st); break;
                case 2: mechanismMenu(st); break;
                case 3: unitMenu(st); break;
                case 4: gearboxMenu(st); break;
                case 5: workerMenu(st); break;
                case 6: polyMenu(st); break;
                case 7: runAutoDemo(); break;
                }
                });
        }
    }
    catch (const std::ios_base::failure&) {
        std::cout << "\nВвод завершён (конец потока). Завершение работы.\n";
    }

    std::cout << "\n=== Конец main (вызовутся деструкторы) ===\n";
    return 0;
}