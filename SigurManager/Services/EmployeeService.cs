using SigurManager.Models.Departments;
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

        internal async Task<Dictionary<long, string>> GetDepartmentPathsAsync()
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
    }
}


