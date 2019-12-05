using System;
using System.Collections.Generic;
using System.Text;
using Xunit;
using Xunit.Abstractions;
//using static MatchRunEngine.MRFunction;
//using static MatchRunReader.FileReader;
//using static MatchRunEngine.DescriptorClass;
//using static MatchRunEngine.Table;
//using static MatchRunEngine.PolicyClass;
//using MatchRunEngine;
using System.IO;
using FluentAssertions;
using System.Linq;
[assembly: CollectionBehavior(CollectionBehavior.CollectionPerAssembly)]

namespace MatchRunTests
{
    public class OutputComparisonTests //: IDisposable
    {
        //private readonly ITestOutputHelper output;
        
        public OutputComparisonTests()//ITestOutputHelper output)
        {
            //this.output = output;
        }

        public class DisposableList<T> : List<T>, IDisposable where T : IDisposable
        {
            public DisposableList(List<T> oldlist)
            {
                foreach (T element in oldlist)
                    this.Add(element);
            }

            public void Dispose()
            {
                foreach (T element in this)
                {
                    element.Dispose();
                }
            }
        }

        [Fact]
        public void HeartPolicyComparisonTest()
        {
            string heart_policy_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Heart Policy\\HeartAllocationPolicy.yml";
            string heart_derived_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Heart Policy\\HeartDerivedFields.yml";
            string heart_screened_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Heart Policy\\HeartScreenedFields.yml";
            string heart_tables_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Heart Policy\\HeartTables.yml";
            string heart_cand_data = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Heart Policy\\HeartCandData.csv";
            string heart_don_data = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Heart Policy\\HeartDonData.csv";

            List<MatchRunEngine.MRFunction.MRCandidate> HeartSortedCands;

            var HeartPolicy = MatchRunEngine.PolicyClass.DeseralizePolicy(heart_policy_file);

            using (var HeartDerivedFields = new DisposableList<MatchRunEngine.IDerivedFieldDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeDerivedInput(heart_derived_file)))
            using (var HeartScreenedFields = new DisposableList<MatchRunEngine.ExpressionFieldDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeScreenedInput(heart_screened_file)))
            using (var HeartTables = new DisposableList<MatchRunEngine.ITableDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeTableInput(heart_tables_file)))
            {
                var HeartRequiredFields = MatchRunReader.FileReader.GetRequiredFields(HeartPolicy, HeartDerivedFields, HeartScreenedFields, HeartTables);
                var HeartCandData = MatchRunEngine.Table.BuildTableFromDescriptor(MatchRunEngine.DescriptorClass.ReturnTableDescriptor("candidate", heart_cand_data));
                var HeartDonData = MatchRunEngine.Table.BuildTableFromDescriptor(MatchRunEngine.DescriptorClass.ReturnTableDescriptor("donor", heart_don_data));
                var HeartCandHeaders = MatchRunEngine.Table.ReturnTableColumns(HeartCandData);
                var HeartDonHeaders = MatchRunEngine.Table.ReturnTableColumns(HeartDonData);
                var HeartFieldList = MatchRunReader.FileReader.CreateFields(HeartRequiredFields, HeartCandHeaders, HeartDonHeaders, HeartDerivedFields, HeartTables);
                var HeartScreenList = MatchRunReader.FileReader.CreateScreenedFields(HeartScreenedFields);
                var HeartCands = MatchRunReader.FileReader.ParseCandidateTable(HeartCandData, HeartRequiredFields);
                var HeartDons = MatchRunReader.FileReader.ParseDonorTable(HeartDonData, HeartRequiredFields);
                (HeartSortedCands, _) = MatchRunEngine.MRFunction.RunMRFunction(HeartPolicy, HeartCands, HeartDons[0], HeartFieldList, HeartScreenList);
                HeartRequiredFields.Clear();
            }

            string heart_temp_output_path = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Output\\heart_temp_output.csv";
            string heart_file_to_compare = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Output\\HeartMatchrun1115116.csv";

            MatchRunEngine.MRFunction.WriteCandidatesToFile(HeartSortedCands, heart_temp_output_path);

            var heart_new_output = File.ReadLines(heart_temp_output_path);
            var heart_standard_output = File.ReadLines(heart_file_to_compare);

            heart_new_output.Should().BeEquivalentTo(heart_standard_output);

            File.Delete(heart_temp_output_path);
        }

        [Fact]
        public void IntestinePolicyComparisonTest()
        {
            string intestine_policy_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Intestine Policy\\IntestineAllocationPolicy.yml";
            string intestine_derived_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Intestine Policy\\IntestineDerivedFields.yml";
            string intestine_screened_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Intestine Policy\\IntestineScreenedFields.yml";
            string intestine_tables_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Intestine Policy\\IntestineTables.yml";
            string intestine_cand_data = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Intestine Policy\\IntestineCandData.csv";
            string intestine_don_data = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Intestine Policy\\IntestineDonData.csv";

            List<MatchRunEngine.MRFunction.MRCandidate> IntestineSortedCands;

            var IntestinePolicy = MatchRunEngine.PolicyClass.DeseralizePolicy(intestine_policy_file);

            using (var IntestineDerivedFields = new DisposableList<MatchRunEngine.IDerivedFieldDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeDerivedInput(intestine_derived_file)))
            using (var IntestineScreenedFields = new DisposableList<MatchRunEngine.ExpressionFieldDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeScreenedInput(intestine_screened_file)))
            using (var IntestineTables = new DisposableList<MatchRunEngine.ITableDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeTableInput(intestine_tables_file)))
            {
                var IntestineRequiredFields = MatchRunReader.FileReader.GetRequiredFields(IntestinePolicy, IntestineDerivedFields, IntestineScreenedFields, IntestineTables);
                var IntestineCandData = MatchRunEngine.Table.BuildTableFromDescriptor(MatchRunEngine.DescriptorClass.ReturnTableDescriptor("candidate", intestine_cand_data));
                var IntestineDonData = MatchRunEngine.Table.BuildTableFromDescriptor(MatchRunEngine.DescriptorClass.ReturnTableDescriptor("donor", intestine_don_data));
                var IntestineCandHeaders = MatchRunEngine.Table.ReturnTableColumns(IntestineCandData);
                var IntestineDonHeaders = MatchRunEngine.Table.ReturnTableColumns(IntestineDonData);
                var IntestineFieldList = MatchRunReader.FileReader.CreateFields(IntestineRequiredFields, IntestineCandHeaders, IntestineDonHeaders, IntestineDerivedFields, IntestineTables);
                var IntestineScreenList = MatchRunReader.FileReader.CreateScreenedFields(IntestineScreenedFields);
                var IntestineCands = MatchRunReader.FileReader.ParseCandidateTable(IntestineCandData, IntestineRequiredFields);
                var IntestineDons = MatchRunReader.FileReader.ParseDonorTable(IntestineDonData, IntestineRequiredFields);
                (IntestineSortedCands, _) = MatchRunEngine.MRFunction.RunMRFunction(IntestinePolicy, IntestineCands, IntestineDons[0], IntestineFieldList, IntestineScreenList);
                IntestineRequiredFields.Clear();
            }

            string intestine_temp_output_path = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Output\\intestine_temp_output.csv";
            string intestine_file_to_compare = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Output\\IntestineMatchrun1111590.csv";

            MatchRunEngine.MRFunction.WriteCandidatesToFile(IntestineSortedCands, intestine_temp_output_path);

            var intestine_new_output = File.ReadLines(intestine_temp_output_path);
            var intestine_standard_output = File.ReadLines(intestine_file_to_compare);

            intestine_new_output.Should().BeEquivalentTo(intestine_standard_output);

            File.Delete(intestine_temp_output_path);
        }

        [Fact]
        public void LiverPolicyComparisonTest()
        {
            string liver_policy_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Liver Policy\\LiverAllocationPolicy_Reduced.yml";
            string liver_derived_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Liver Policy\\LiverDerivedFields.yml";
            string liver_screened_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Liver Policy\\LiverScreenedFields.yml";
            string liver_tables_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Liver Policy\\LiverTables.yml";
            string liver_cand_data = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Liver Policy\\LiverCandData.csv";
            string liver_don_data = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Liver Policy\\LiverDonData.csv";

            List<MatchRunEngine.MRFunction.MRCandidate> LiverSortedCands;

            var LiverPolicy = MatchRunEngine.PolicyClass.DeseralizePolicy(liver_policy_file);

            using (var LiverDerivedFields = new DisposableList<MatchRunEngine.IDerivedFieldDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeDerivedInput(liver_derived_file)))
            using (var LiverScreenedFields = new DisposableList<MatchRunEngine.ExpressionFieldDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeScreenedInput(liver_screened_file)))
            using (var LiverTables = new DisposableList<MatchRunEngine.ITableDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeTableInput(liver_tables_file)))
            {
                var LiverRequiredFields = MatchRunReader.FileReader.GetRequiredFields(LiverPolicy, LiverDerivedFields, LiverScreenedFields, LiverTables);
                var LiverCandData = MatchRunEngine.Table.BuildTableFromDescriptor(MatchRunEngine.DescriptorClass.ReturnTableDescriptor("candidate", liver_cand_data));
                var LiverDonData = MatchRunEngine.Table.BuildTableFromDescriptor(MatchRunEngine.DescriptorClass.ReturnTableDescriptor("donor", liver_don_data));
                var LiverCandHeaders = MatchRunEngine.Table.ReturnTableColumns(LiverCandData);
                var LiverDonHeaders = MatchRunEngine.Table.ReturnTableColumns(LiverDonData);
                var LiverFieldList = MatchRunReader.FileReader.CreateFields(LiverRequiredFields, LiverCandHeaders, LiverDonHeaders, LiverDerivedFields, LiverTables);
                var LiverScreenList = MatchRunReader.FileReader.CreateScreenedFields(LiverScreenedFields);
                var LiverCands = MatchRunReader.FileReader.ParseCandidateTable(LiverCandData, LiverRequiredFields);
                var LiverDons = MatchRunReader.FileReader.ParseDonorTable(LiverDonData, LiverRequiredFields);
                (LiverSortedCands, _) = MatchRunEngine.MRFunction.RunMRFunction(LiverPolicy, LiverCands, LiverDons[0], LiverFieldList, LiverScreenList);
                LiverRequiredFields.Clear();
            }

            string liver_temp_output_path = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Output\\liver_temp_output.csv";
            string liver_file_to_compare = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Output\\LiverMatchrun1111923.csv";

            MatchRunEngine.MRFunction.WriteCandidatesToFile(LiverSortedCands, liver_temp_output_path);

            List<string> liver_new_output = File.ReadLines(liver_temp_output_path).ToList();
            List<string> liver_standard_output = File.ReadLines(liver_file_to_compare).ToList();

            liver_new_output.Should().BeEquivalentTo(liver_standard_output);

            File.Delete(liver_temp_output_path);
        }

        [Fact]
        public void LungPolicyComparisonTest()
        {
            string lung_policy_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Lung Policy\\LungAllocationPolicy.yml";
            string lung_derived_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Lung Policy\\LungDerivedFields.yml";
            string lung_screened_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Lung Policy\\LungScreenedFields.yml";
            string lung_tables_file = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Lung Policy\\LungTables.yml";
            string lung_cand_data = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Lung Policy\\LungCandData.csv";
            string lung_don_data = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Lung Policy\\LungDonData.csv";

            List<MatchRunEngine.MRFunction.MRCandidate> LungSortedCands;

            var LungPolicy = MatchRunEngine.PolicyClass.DeseralizePolicy(lung_policy_file);

            using (var LungDerivedFields = new DisposableList<MatchRunEngine.IDerivedFieldDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeDerivedInput(lung_derived_file)))
            using (var LungScreenedFields = new DisposableList<MatchRunEngine.ExpressionFieldDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeScreenedInput(lung_screened_file)))
            using (var LungTables = new DisposableList<MatchRunEngine.ITableDescriptor>(MatchRunEngine.DescriptorClass.DeseralizeTableInput(lung_tables_file)))
            {
                var LungRequiredFields = MatchRunReader.FileReader.GetRequiredFields(LungPolicy, LungDerivedFields, LungScreenedFields, LungTables);
                var LungCandData = MatchRunEngine.Table.BuildTableFromDescriptor(MatchRunEngine.DescriptorClass.ReturnTableDescriptor("candidate", lung_cand_data));
                var LungDonData = MatchRunEngine.Table.BuildTableFromDescriptor(MatchRunEngine.DescriptorClass.ReturnTableDescriptor("donor", lung_don_data));
                var LungCandHeaders = MatchRunEngine.Table.ReturnTableColumns(LungCandData);
                var LungDonHeaders = MatchRunEngine.Table.ReturnTableColumns(LungDonData);
                var LungFieldList = MatchRunReader.FileReader.CreateFields(LungRequiredFields, LungCandHeaders, LungDonHeaders, LungDerivedFields, LungTables);
                var LungScreenList = MatchRunReader.FileReader.CreateScreenedFields(LungScreenedFields);
                var LungCands = MatchRunReader.FileReader.ParseCandidateTable(LungCandData, LungRequiredFields);
                var LungDons = MatchRunReader.FileReader.ParseDonorTable(LungDonData, LungRequiredFields);
                (LungSortedCands, _) = MatchRunEngine.MRFunction.RunMRFunction(LungPolicy, LungCands, LungDons[0], LungFieldList, LungScreenList);
                LungRequiredFields.Clear();
            }

            string lung_temp_output_path = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Output\\lung_temp_output.csv";
            string lung_file_to_compare = "..\\..\\..\\..\\..\\..\\Policy_Implementation\\Output\\LungMatchrun1152752.csv";

            MatchRunEngine.MRFunction.WriteCandidatesToFile(LungSortedCands, lung_temp_output_path);

            List<string> lung_new_output = File.ReadLines(lung_temp_output_path).ToList();
            List<string> lung_standard_output = File.ReadLines(lung_file_to_compare).ToList();

            lung_new_output.Should().BeEquivalentTo(lung_standard_output);

            File.Delete(lung_temp_output_path);
        }
    }
}
