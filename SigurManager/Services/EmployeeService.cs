using SigurManager.Models.Departments;
using SigurManager.Models.AccessPoints;
using SigurManager.Models.Employees;

namespace SigurManager.Services
{
    public class EmployeeService
    {
        private const int PageSize = 50;
        private const string EmployeesEndpoint = "/api/v1/employees";
        private const string AuditEndpoint = "/api/v1/audit";
        private const string DepartmentsEndpoint = "/api/v1/departments";
        private const int AuditPageSize = 3000;

        private readonly ApiService _apiService;

        public EmployeeService(ApiService apiService)
        {
            _apiService = apiService;
        }

        internal async Task<List<Employee>> GetEmployeesAsync()
        {
            List<Employee> employees = [];
            int offset = 0;

            while (true)
            {
                string endpoint = $"{EmployeesEndpoint}?limit={PageSize}&offset={offset}";
                List<Employee>? page = await _apiService.GetAsync<List<Employee>>(endpoint);

                if (page is null || page.Count == 0)
                {
                    break;
                }

                employees.AddRange(page);

                if (page.Count < PageSize)
                {
                    break;
                }

                offset += page.Count;
            }

            return employees;
        }

        internal async Task<Dictionary<long, List<PersonnelPass>>> GetEmployeeCardsAsync()
        {
            const int pageSize = 3000;
            List<EmployeeCardBinding> bindings = [];
            int offset = 0;
            while (true)
            {
                var page = await _apiService.GetAsync<List<EmployeeCardBinding>>(
                    $"/api/v1/bindings/employees-cards?limit={pageSize}&offset={offset}");
                if (page is null || page.Count == 0)
                    break;
                bindings.AddRange(page);
                if (page.Count < pageSize)
                    break;
                offset += page.Count;
            }

            var cards = new Dictionary<long, Card>();
            foreach (long[] ids in bindings.Where(binding => binding.CardId.HasValue)
                         .Select(binding => binding.CardId!.Value).Distinct().Chunk(100))
            {
                string filters = string.Join("&", ids.Select(id => $"id={id}"));
                offset = 0;
                while (true)
                {
                    var page = await _apiService.GetAsync<List<Card>>(
                        $"/api/v1/cards?{filters}&limit={pageSize}&offset={offset}");
                    if (page is null || page.Count == 0)
                        break;
                    foreach (Card card in page)
                        if (card.Id is long id)
                            cards[id] = card;
                    if (page.Count < pageSize)
                        break;
                    offset += page.Count;
                }
            }

            return bindings.Where(binding => binding.EmployeeId.HasValue && binding.CardId.HasValue)
                .GroupBy(binding => binding.EmployeeId!.Value)
                .ToDictionary(group => group.Key, group => group.Select(binding =>
                {
                    cards.TryGetValue(binding.CardId!.Value, out Card? card);
                    return new PersonnelPass(card?.FormattedValue ?? card?.Value,
                        binding.Format ?? card?.Format, binding.StartDate, binding.ExpirationDate);
                }).ToList());
        }
        internal async Task<Dictionary<long, string>> GetEmployeeCreationOperatorsAsync()
        {
            Dictionary<long, string> operatorsByEmployeeId = [];
            int offset = 0;

            while (true)
            {
                string endpoint = $"{AuditEndpoint}?objectType=EMPLOYEE&action=EMP_CREATE&limit={AuditPageSize}&offset={offset}&sortBy=time&sortOrder=ASC";
                List<AuditLogEntry>? page = await _apiService.GetAsync<List<AuditLogEntry>>(endpoint);

                if (page is null || page.Count == 0)
                    break;

                foreach (AuditLogEntry entry in page)
                {
                    if (entry.ObjectId is int employeeId && !string.IsNullOrWhiteSpace(entry.OperatorLogin))
                        operatorsByEmployeeId.TryAdd(employeeId, entry.OperatorLogin);
                }

                if (page.Count < AuditPageSize)
                    break;

                offset += page.Count;
            }

            return operatorsByEmployeeId;
        }

        internal async Task<List<Department>> GetDepartmentsAsync()
        {
            Dictionary<long, Department> departments = [];
            int offset = 0;
            const int pageSize = 3000;
            while (true)
            {
                List<Department>? page = await _apiService.GetAsync<List<Department>>(
                    $"{DepartmentsEndpoint}?limit={pageSize}&offset={offset}");
                if (page is null || page.Count == 0)
                    break;
                foreach (Department department in page)
                    if (department.Id is long id)
                        departments[id] = department;
                if (page.Count < pageSize)
                    break;
                offset += page.Count;
            }
            return departments.Values.ToList();
        }

        internal async Task<Dictionary<long, string>> GetDepartmentPathsAsync()
        {
            Dictionary<long, Department> departments = (await GetDepartmentsAsync())
                .Where(department => department.Id.HasValue)
                .ToDictionary(department => department.Id!.Value);
            Dictionary<long, string> paths = [];
            foreach (long id in departments.Keys)
            {
                List<string> names = [];
                HashSet<long> visited = [];
                long currentId = id;

                while (currentId != 0 && visited.Add(currentId) &&
                       departments.TryGetValue(currentId, out Department? department))
                {
                    if (!string.IsNullOrWhiteSpace(department.Name))
                        names.Add(department.Name);
                    currentId = department.ParentId ?? 0;
                }

                names.Reverse();
                if (names.Count > 0)
                    paths[id] = string.Join(" / ", names);
            }

            return paths;
        }

        internal async Task<Dictionary<long, string>> GetEmployeeAccessPointsAsync()
        {
            const int pageSize = 3000;
            const string bindingsEndpoint = "/api/v1/bindings/employees-accesspoints";
            const string pointsEndpoint = "/api/v1/accesspoints";
            List<EmployeeAccessPointBinding> bindings = [];
            int offset = 0;
            while (true)
            {
                List<EmployeeAccessPointBinding>? page = await _apiService.GetAsync<List<EmployeeAccessPointBinding>>(
                    $"{bindingsEndpoint}?limit={pageSize}&offset={offset}");
                if (page is null || page.Count == 0)
                    break;
                bindings.AddRange(page);
                if (page.Count < pageSize)
                    break;
                offset += page.Count;
            }

            if (bindings.Count == 0)
                return [];

            Dictionary<long, string> names = [];
            offset = 0;
            while (true)
            {
                List<AccessPoint>? page = await _apiService.GetAsync<List<AccessPoint>>(
                    $"{pointsEndpoint}?limit={pageSize}&offset={offset}");
                if (page is null || page.Count == 0)
                    break;
                foreach (AccessPoint point in page)
                    if (point.Id is long id && !string.IsNullOrWhiteSpace(point.Name))
                        names[id] = point.Name;
                if (page.Count < pageSize)
                    break;
                offset += page.Count;
            }

            return bindings
                .Where(binding => binding.EmployeeId.HasValue && binding.AccessPointId.HasValue)
                .GroupBy(binding => binding.EmployeeId!.Value)
                .ToDictionary(group => group.Key, group => string.Join(", ", group
                    .Select(binding => binding.AccessPointId!.Value)
                    .Distinct()
                    .Select(id => names.TryGetValue(id, out string? name) ? name : $"ID {id}")
                    .OrderBy(name => name, StringComparer.CurrentCulture)));
        }
    }
}


